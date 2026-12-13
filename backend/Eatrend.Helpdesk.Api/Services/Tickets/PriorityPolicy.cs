using Eatrend.Helpdesk.Api.Models;

namespace Eatrend.Helpdesk.Api.Services.Tickets;

public static class PriorityPolicy
{
    public static string PromptRules => "Priority matrix (use these exact values): " + string.Join("; ",
        from BusinessImpact impact in Enum.GetValues<BusinessImpact>()
        from Urgency urgency in Enum.GetValues<Urgency>()
        select $"{impact}+{urgency}={Recommend(impact, urgency)}") + ". Explain any exceptional deviation.";

    public static TicketPriority Recommend(BusinessImpact impact, Urgency urgency) => (impact, urgency) switch
    {
        (BusinessImpact.Organization, Urgency.High) => TicketPriority.Critical,
        (BusinessImpact.Organization, Urgency.Medium) => TicketPriority.High,
        (BusinessImpact.Organization, Urgency.Low) => TicketPriority.Medium,
        (BusinessImpact.Department, Urgency.High) => TicketPriority.High,
        (BusinessImpact.Department, _) => TicketPriority.Medium,
        (BusinessImpact.Individual, Urgency.High) => TicketPriority.Medium,
        _ => TicketPriority.Low,
    };
}
