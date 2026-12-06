using System.Security.Cryptography;
using System.Text;
using Eatrend.Helpdesk.Api.Data;
using Eatrend.Helpdesk.Api.DTOs;
using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.AI;
using Eatrend.Helpdesk.Api.Services.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Eatrend.Helpdesk.Api.Services.Tickets;

public sealed class TicketWorkflow(HelpdeskDbContext db, IAiAnalyzer analyzer, MockTopdeskClient topdesk, MailpitNotifier notifier, ILogger<TicketWorkflow> logger)
{
    public async Task<(Ticket Ticket, bool Duplicate)> SubmitAsync(CreateTicketRequest request, CancellationToken cancellationToken)
    {
        string hash = ComputeHash(request);
        Ticket? existing = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(
            ticket => ticket.IdempotencyKey == request.IdempotencyKey || ticket.ContentHash == hash, cancellationToken);
        if (existing is not null) return (existing, true);

        Ticket ticket = new()
        {
            ReporterName = request.ReporterName.Trim(), ReporterEmail = request.ReporterEmail.Trim(),
            Location = request.Location.Trim(), Title = request.Title.Trim(), Description = request.Description.Trim(),
            IdempotencyKey = request.IdempotencyKey, ContentHash = hash,
        };
        db.Tickets.Add(ticket);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException)
        {
            db.Entry(ticket).State = EntityState.Detached;
            Ticket duplicate = await db.Tickets.AsNoTracking().FirstAsync(
                candidate => candidate.IdempotencyKey == request.IdempotencyKey || candidate.ContentHash == hash, cancellationToken);
            return (duplicate, true);
        }

        try
        {
            AiAssessment assessment = await analyzer.AnalyzeAsync(ticket.Title, ticket.Description, cancellationToken);
            ticket.Category = assessment.Category;
            ticket.Priority = assessment.Priority;
            ticket.BusinessImpact = assessment.BusinessImpact;
            ticket.Urgency = assessment.Urgency;
            ticket.AiSummary = assessment.Summary;
            ticket.SuggestedSolution = assessment.SuggestedSolution;
            ticket.PriorityReason = assessment.PriorityReason;
            ticket.RequiresHumanReview = assessment.RequiresHumanReview;
            ticket.Status = assessment.RequiresHumanReview ? TicketStatus.NeedsHumanReview : TicketStatus.Created;
            ticket.ExternalTicketId = await topdesk.CreateAsync(ticket.Id, assessment.Summary, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning("Ticket processing failed for {TicketId}: {FailureType}", ticket.Id, exception.GetType().Name);
            ticket.RequiresHumanReview = true;
            ticket.Status = TicketStatus.NeedsHumanReview;
        }
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await notifier.SendAsync(ticket, cancellationToken);
        return (ticket, false);
    }

    private static string ComputeHash(CreateTicketRequest request)
    {
        string normalized = string.Join('|', request.ReporterEmail.Trim().ToLowerInvariant(),
            request.Location.Trim().ToLowerInvariant(), request.Title.Trim().ToLowerInvariant(),
            request.Description.Trim().ToLowerInvariant());
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }
}
