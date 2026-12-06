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
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new ProblemDetails { Title = "Invalid pagination" });
        IQueryable<Ticket> query = db.Tickets.AsNoTracking().Where(ticket => ticket.Status != TicketStatus.Processing);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(ticket => ticket.Title.Contains(search) || ticket.AiSummary!.Contains(search));
        if (priority is not null) query = query.Where(ticket => ticket.Priority == priority);
        int total = await query.CountAsync(cancellationToken);
        List<Ticket> tickets = await query.OrderByDescending(ticket => ticket.Priority).ThenByDescending(ticket => ticket.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return Ok(new { items = tickets.Select(TicketResponse.From), total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TicketResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        Ticket? ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        return ticket is null ? NotFound(new ProblemDetails { Title = "Ticket not found" }) : Ok(TicketResponse.From(ticket));
    }

    [HttpPost]
    public async Task<ActionResult<TicketResponse>> Post(CreateTicketRequest request, CancellationToken cancellationToken)
    {
        if (new[] { request.ReporterName, request.ReporterEmail, request.Location, request.Title, request.Description, request.IdempotencyKey }
            .Any(string.IsNullOrWhiteSpace)) return BadRequest(new ProblemDetails { Title = "Required fields cannot be blank" });
        (Ticket ticket, bool duplicate) = await workflow.SubmitAsync(request, cancellationToken);
        if (duplicate) return Ok(TicketResponse.From(ticket));
        return CreatedAtAction(nameof(Get), new { id = ticket.Id }, TicketResponse.From(ticket));
    }
}
