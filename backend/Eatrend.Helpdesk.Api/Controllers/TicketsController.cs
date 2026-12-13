using Eatrend.Helpdesk.Api.Data;
using Eatrend.Helpdesk.Api.DTOs;
using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.Tickets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Eatrend.Helpdesk.Api.Controllers;

[ApiController]
[Route("api/tickets")]
public sealed class TicketsController(HelpdeskDbContext db, TicketWorkflow workflow) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 12,
        [FromQuery] string? search = null, [FromQuery] TicketPriority? priority = null, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new ProblemDetails { Title = "Érvénytelen lapozási adatok" });
        IQueryable<Ticket> query = db.Tickets.AsNoTracking().Where(ticket => ticket.Status != TicketStatus.Processing);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(ticket => ticket.Title.Contains(search) || ticket.AiSummary!.Contains(search));
        if (priority is not null) query = query.Where(ticket => ticket.Priority == priority);
        int total = await query.CountAsync(cancellationToken);
        List<Ticket> tickets = await query.OrderByDescending(ticket => ticket.Priority).ThenByDescending(ticket => ticket.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return Ok(new { items = tickets.Select(TicketResponse.From), total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TicketDetailResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        Ticket? ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        return ticket is null ? NotFound(new ProblemDetails { Title = "A hibajegy nem található" }) : Ok(TicketDetailResponse.From(ticket));
    }

    [HttpPost]
    [RequestSizeLimit(64 * 1024)]
    public async Task<ActionResult<TicketResponse>> Post(CreateTicketRequest request, CancellationToken cancellationToken)
    {
        if (new[] { request.ReporterName, request.ReporterEmail, request.Location, request.Title, request.Description, request.IdempotencyKey }
            .Any(string.IsNullOrWhiteSpace)) return BadRequest(new ProblemDetails { Title = "A kötelező mezők nem lehetnek üresek" });
        (Ticket ticket, bool duplicate) = await workflow.SubmitAsync(request, cancellationToken);
        if (duplicate) return Ok(TicketResponse.From(ticket));
        return CreatedAtAction(nameof(Get), new { id = ticket.Id }, TicketResponse.From(ticket));
    }

    [HttpPost("{id:guid}/close")]
    public async Task<ActionResult<TicketDetailResponse>> Close(Guid id, CancellationToken cancellationToken)
    {
        Ticket? ticket = await db.Tickets.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (ticket is null) return NotFound(new ProblemDetails { Title = "A hibajegy nem található" });
        if (ticket.Status == TicketStatus.Processing)
            return Conflict(new ProblemDetails { Title = "Feldolgozás alatt álló jegy nem zárható le" });
        ticket.Status = TicketStatus.Closed;
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(TicketDetailResponse.From(ticket));
    }

    [HttpPost("{id:guid}/approve")]
    public async Task<ActionResult<TicketDetailResponse>> Approve(Guid id, CancellationToken cancellationToken)
    {
        try { return Ok(TicketDetailResponse.From(await workflow.ApproveAsync(id, cancellationToken))); }
        catch (KeyNotFoundException) { return NotFound(new ProblemDetails { Title = "A hibajegy nem található" }); }
        catch (InvalidOperationException) { return Conflict(new ProblemDetails { Title = "A hibajegy nem vár jóváhagyásra" }); }
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<ActionResult<TicketDetailResponse>> Reject(Guid id, CancellationToken cancellationToken)
    {
        try { return Ok(TicketDetailResponse.From(await workflow.RejectAsync(id, cancellationToken))); }
        catch (KeyNotFoundException) { return NotFound(new ProblemDetails { Title = "A hibajegy nem található" }); }
        catch (InvalidOperationException) { return Conflict(new ProblemDetails { Title = "A hibajegy nem vár jóváhagyásra" }); }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        Ticket? ticket = await db.Tickets.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (ticket is null) return NotFound(new ProblemDetails { Title = "A hibajegy nem található" });
        if (ticket.Status == TicketStatus.Processing)
            return Conflict(new ProblemDetails { Title = "Feldolgozás alatt álló jegy nem törölhető" });
        db.Tickets.Remove(ticket);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
