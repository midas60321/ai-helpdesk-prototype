using Eatrend.Helpdesk.Api.Data;
using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Eatrend.Helpdesk.Api.Controllers;

[ApiController]
[Route("api/mock-topdesk/tickets")]
public sealed class MockTopdeskController(HelpdeskDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MockTopdeskTicket>>> GetAll(CancellationToken cancellationToken)
    {
        List<Ticket> tickets = await db.Tickets.AsNoTracking()
            .Where(ticket => ticket.ExternalTicketId != null)
            .OrderByDescending(ticket => ticket.Id)
            .Take(100)
            .ToListAsync(cancellationToken);
        return Ok(tickets.Select(ticket => new MockTopdeskTicket(ticket.ExternalTicketId!, ticket.Id, ticket.Status,
            ticket.Category, ticket.Priority, InputSafety.ForAi(ticket.AiSummary ?? string.Empty))).ToList());
    }

    [HttpPost]
    public ActionResult<object> Create([FromBody] MockTopdeskRequest request)
    {
        if (request.TicketId == Guid.Empty || string.IsNullOrWhiteSpace(request.Summary))
            return BadRequest(new ProblemDetails { Title = "Invalid ticket" });
        return Ok(new { id = $"HD-{request.TicketId.ToString("N")[..8].ToUpperInvariant()}" });
    }
}

public sealed record MockTopdeskRequest(Guid TicketId, string Summary);
public sealed record MockTopdeskTicket(string ExternalTicketId, Guid Id, TicketStatus Status,
    TicketCategory? Category, TicketPriority? Priority, string? Summary);
