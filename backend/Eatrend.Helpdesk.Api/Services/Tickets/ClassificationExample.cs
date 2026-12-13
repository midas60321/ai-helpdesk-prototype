using System.Text.Json.Serialization;
using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.Security;

namespace Eatrend.Helpdesk.Api.Services.Tickets;

public sealed record ClassificationExample([property: JsonRequired] string Scenario,
    [property: JsonRequired] BusinessImpact Impact, [property: JsonRequired] Urgency Urgency)
{
    public bool IsValid() => Scenario is { Length: > 0 and <= 200 } && !string.IsNullOrWhiteSpace(Scenario)
        && Enum.IsDefined(Impact) && Enum.IsDefined(Urgency)
        && !InputSafety.HasInstructionAttack(Scenario) && !InputSafety.HasCredentials(Scenario);
}
