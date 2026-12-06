using Eatrend.Helpdesk.Api.DTOs;

namespace Eatrend.Helpdesk.Api.Services.AI;

public interface IAiAnalyzer
{
    Task<AiAssessment> AnalyzeAsync(string title, string description, CancellationToken cancellationToken);
}
