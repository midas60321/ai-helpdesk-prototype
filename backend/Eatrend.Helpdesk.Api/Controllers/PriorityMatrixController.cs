using Eatrend.Helpdesk.Api.Data;
using Eatrend.Helpdesk.Api.Services.Tickets;
using Microsoft.AspNetCore.Mvc;

namespace Eatrend.Helpdesk.Api.Controllers;

[ApiController]
[Route("api/priority-matrix")]
public sealed class PriorityMatrixController(HelpdeskDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<PriorityMatrix> Get(CancellationToken cancellationToken) => PriorityMatrix.LoadAsync(db, cancellationToken);

    [HttpPut]
    [RequestSizeLimit(16384)]
    public async Task<ActionResult<PriorityMatrix>> Put(PriorityMatrix matrix, CancellationToken cancellationToken)
    {
        if (!matrix.IsValid()) return BadRequest(new ProblemDetails { Title = "Exactly nine valid priorities are required." });
        if (!matrix.HasValidExamples()) return BadRequest(new ProblemDetails
        {
            Title = "Use up to ten examples with 1–200 characters, valid impact and urgency, and no credentials or embedded instructions.",
        });
        await matrix.SaveAsync(db, cancellationToken);
        return Ok(matrix);
    }
}
