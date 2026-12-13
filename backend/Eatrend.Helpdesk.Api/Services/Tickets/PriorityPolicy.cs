using Eatrend.Helpdesk.Api.Models;

namespace Eatrend.Helpdesk.Api.Services.Tickets;

public static class PriorityPolicy
{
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
