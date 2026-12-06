using Microsoft.AspNetCore.Mvc;

namespace Eatrend.Helpdesk.Api.Controllers;

[ApiController]
[Route("api/mock-topdesk/tickets")]
public sealed class MockTopdeskController : ControllerBase
{
    [HttpPost]
    public ActionResult<object> Create([FromBody] MockTopdeskRequest request)
    {
        if (request.TicketId == Guid.Empty || string.IsNullOrWhiteSpace(request.Summary))
            return BadRequest(new ProblemDetails { Title = "Invalid ticket" });
        return Ok(new { id = $"HD-{request.TicketId.ToString("N")[..8].ToUpperInvariant()}" });
    }
}

public sealed record MockTopdeskRequest(Guid TicketId, string Summary);
