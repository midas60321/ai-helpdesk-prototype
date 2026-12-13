using System.Security.Cryptography;
using System.Text;
using System.Diagnostics;
using Eatrend.Helpdesk.Api.Data;
using Eatrend.Helpdesk.Api.DTOs;
using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.AI;
using Eatrend.Helpdesk.Api.Services.Notifications;
using Eatrend.Helpdesk.Api.Services.Security;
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

        PriorityMatrix matrix = await PriorityMatrix.LoadAsync(db, cancellationToken);
        string rawIssue = $"{request.Title} {request.Description}";
        string correlationId = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
        bool suspicious = InputSafety.HasInstructionAttack(rawIssue);
        bool containsCredential = InputSafety.HasCredentials(rawIssue);
        bool physicalIncident = PhysicalIncidentRule.Matches(request.Title, request.Description);

        Ticket ticket = new()
        {
            ReporterName = request.ReporterName.Trim(), ReporterEmail = request.ReporterEmail.Trim(),
            Location = request.Location.Trim(), Title = request.Title.Trim(),
            Description = request.Description.Trim(),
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

        if (containsCredential)
            logger.LogWarning("Sensitive input detected for {TicketId}: {ReasonCode}", ticket.Id, "CredentialPattern");

        try
        {
            if (suspicious)
                throw new InvalidOperationException("SuspiciousOrSensitiveInput");
            CloudflareAnalyzer? remote = analyzer as CloudflareAnalyzer;
            ticket.AnalysisProvider = physicalIncident ? TicketAnalysisProvider.PhysicalIncidentRule
                : remote?.Provider ?? TicketAnalysisProvider.Mock;
            Stopwatch aiTimer = Stopwatch.StartNew();
            AiAssessment assessment;
            try
            {
                assessment = physicalIncident ? PhysicalIncidentRule.Assess(matrix.AutoApprovePhysicalIncidents)
                    : remote is not null ? await remote.AnalyzeAsync(ticket.Title, ticket.Description, matrix, cancellationToken)
                    : await analyzer.AnalyzeAsync(ticket.Title, ticket.Description, cancellationToken);
                logger.LogInformation("AI workflow completed CorrelationId={CorrelationId} TicketId={TicketId} Model={Model} DurationMs={DurationMs} Timeout={Timeout} Fallback={Fallback}",
                    correlationId, ticket.Id, ticket.AnalysisProvider, aiTimer.ElapsedMilliseconds, false, false);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("AI workflow fallback CorrelationId={CorrelationId} TicketId={TicketId} Model={Model} DurationMs={DurationMs} Timeout={Timeout} Fallback={Fallback} FailureType={FailureType} HttpStatus={HttpStatus}",
                    correlationId, ticket.Id, ticket.AnalysisProvider, aiTimer.ElapsedMilliseconds, exception is TaskCanceledException or TimeoutException, true,
                    exception.GetType().Name, exception is HttpRequestException requestException ? (int?)requestException.StatusCode : null);
                throw;
            }
            ticket.Category = assessment.Category;
            ticket.BusinessImpact = assessment.BusinessImpact;
            ticket.Urgency = assessment.Urgency;
            ticket.AiSummary = assessment.Summary;
            ticket.SuggestedSolution = assessment.SuggestedSolution;
            TicketPriority rulePriority = physicalIncident ? TicketPriority.Critical : matrix.Recommend(assessment.BusinessImpact, assessment.Urgency);
            bool useAiPriority = ticket.AnalysisProvider == TicketAnalysisProvider.Cloudflare;
            ticket.Priority = useAiPriority ? assessment.Priority : rulePriority;
            ticket.PriorityReason = useAiPriority
                ? $"{assessment.PriorityReason} AI priority: {assessment.Priority}. Matrix recommendation: {rulePriority}."
                : assessment.PriorityReason;
            if (useAiPriority && assessment.Priority != rulePriority)
                logger.LogInformation("AI priority differs from matrix TicketId={TicketId} AiPriority={AiPriority} MatrixPriority={MatrixPriority}",
                    ticket.Id, assessment.Priority, rulePriority);
            if (containsCredential)
                ticket.PriorityReason += " Maszkolt azonosító vagy hitelesítési adat szerepel a bejelentésben; emberi ellenőrzés szükséges.";
            ticket.RequiresHumanReview = containsCredential || assessment.RequiresHumanReview || assessment.Category == TicketCategory.Other;
            ticket.Status = ticket.RequiresHumanReview ? TicketStatus.NeedsHumanReview : TicketStatus.Created;
            if (!ticket.RequiresHumanReview)
                ticket.ExternalTicketId = await topdesk.CreateAsync(ticket.Id, InputSafety.ForAi(assessment.Summary), cancellationToken);
            logger.LogInformation("Ticket analysis completed CorrelationId={CorrelationId} TicketId={TicketId} Status={Status} HumanReview={HumanReview}", correlationId, ticket.Id, ticket.Status, ticket.RequiresHumanReview);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            int? upstreamStatus = exception is HttpRequestException httpException && httpException.StatusCode is not null
                ? (int)httpException.StatusCode.Value : null;
            logger.LogWarning("Ticket processing failed CorrelationId={CorrelationId} TicketId={TicketId} FailureType={FailureType} HttpStatus={HttpStatus} Timeout={Timeout} Fallback={Fallback}",
                correlationId, ticket.Id, exception.GetType().Name, upstreamStatus, exception is TaskCanceledException or TimeoutException, true);
            bool aiFailed = ticket.Category is null;
            if (aiFailed)
            {
                ticket.AnalysisProvider = TicketAnalysisProvider.LocalFallback;
                AiAssessment fallback = physicalIncident ? PhysicalIncidentRule.Assess(false)
                    : await new MockAiAnalyzer().AnalyzeAsync(ticket.Title, ticket.Description, cancellationToken);
                ticket.Category = fallback.Category;
                ticket.Priority = physicalIncident ? TicketPriority.Critical : matrix.Recommend(fallback.BusinessImpact, fallback.Urgency);
                ticket.BusinessImpact = fallback.BusinessImpact;
                ticket.Urgency = fallback.Urgency;
                ticket.AiSummary = fallback.Summary;
                ticket.SuggestedSolution = fallback.SuggestedSolution;
                ticket.PriorityReason = fallback.PriorityReason;
            }
            ticket.RequiresHumanReview = true;
            ticket.Status = TicketStatus.NeedsHumanReview;
            ticket.PriorityReason += " Emberi jóváhagyás szükséges a szimulált külső jegy létrehozása előtt.";
            string failureNote = suspicious ? "Gyanús vagy érzékeny adat érkezett. Külső AI nem kapta meg a bejelentést; emberi ellenőrzés szükséges."
                : aiFailed ? "Az AI-feldolgozás nem sikerült. Helyi előzetes javaslat készült; emberi ellenőrzés szükséges."
                : "A szimulált TOPdesk API-hívás nem sikerült. Az AI-javaslat megmaradt; emberi ellenőrzés szükséges.";
            ticket.PriorityReason = $"{ticket.PriorityReason} {failureNote}".Trim();
        }
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await notifier.SendAsync(ticket, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Ticket processing finished CorrelationId={CorrelationId} TicketId={TicketId} Status={Status} HumanReview={HumanReview} Fallback={Fallback}",
            correlationId, ticket.Id, ticket.Status, ticket.RequiresHumanReview, ticket.AnalysisProvider == TicketAnalysisProvider.LocalFallback);
        return (ticket, false);
    }

    public async Task<Ticket> ApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        Ticket ticket = await db.Tickets.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("Ticket not found");
        if (ticket.Status != TicketStatus.NeedsHumanReview) throw new InvalidOperationException("Ticket is not awaiting review");
        string externalId;
        try { externalId = await topdesk.CreateAsync(ticket.Id, InputSafety.ForAi(ticket.AiSummary ?? ticket.Title), cancellationToken); }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Ticket approval failed TicketId={TicketId} FailureType={FailureType} HttpStatus={HttpStatus}", ticket.Id, exception.GetType().Name,
                exception is HttpRequestException requestException ? (int?)requestException.StatusCode : null);
            throw;
        }
        ticket.ExternalTicketId = externalId;
        ticket.RequiresHumanReview = false;
        ticket.Status = TicketStatus.Created;
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await notifier.SendAsync(ticket, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Ticket approved TicketId={TicketId} Status={Status}", ticket.Id, ticket.Status);
        return ticket;
    }

    public async Task<Ticket> RejectAsync(Guid id, CancellationToken cancellationToken)
    {
        Ticket ticket = await db.Tickets.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("Ticket not found");
        if (ticket.Status != TicketStatus.NeedsHumanReview) throw new InvalidOperationException("Ticket is not awaiting review");
        ticket.RequiresHumanReview = false;
        ticket.Status = TicketStatus.Rejected;
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Ticket rejected TicketId={TicketId} Status={Status}", ticket.Id, ticket.Status);
        return ticket;
    }

    private static string ComputeHash(CreateTicketRequest request)
    {
        string normalized = string.Join('|', request.ReporterEmail.Trim().ToLowerInvariant(),
            request.Location.Trim().ToLowerInvariant(), request.Title.Trim().ToLowerInvariant(),
            request.Description.Trim().ToLowerInvariant());
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }
}
