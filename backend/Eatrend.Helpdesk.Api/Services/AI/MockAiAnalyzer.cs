using Eatrend.Helpdesk.Api.DTOs;
using Eatrend.Helpdesk.Api.Models;

namespace Eatrend.Helpdesk.Api.Services.AI;

public sealed class MockAiAnalyzer : IAiAnalyzer
{
    public Task<AiAssessment> AnalyzeAsync(string title, string description, CancellationToken cancellationToken)
    {
        string text = $"{title} {description}".ToLowerInvariant();
        TicketCategory category = text.Contains("adathalász") || text.Contains("phishing") ? TicketCategory.ItSecurity
            : text.Contains("jelsz") || text.Contains("password") || text.Contains("fiók") ? TicketCategory.AccessManagement
            : text.Contains("hálózat") || text.Contains("network") || text.Contains("wi-fi") || text.Contains("internet") ? TicketCategory.Network
            : text.Contains("nyomtat") || text.Contains("printer") || text.Contains("monitor") ? TicketCategory.Hardware : TicketCategory.Other;
        BusinessImpact impact = text.Contains("vállalat") || text.Contains("organization") ? BusinessImpact.Organization
            : text.Contains("osztály") || text.Contains("department") ? BusinessImpact.Department : BusinessImpact.Individual;
        Urgency urgency = text.Contains("leáll") || text.Contains("nem elérhető") || text.Contains("down") ? Urgency.High
            : text.Contains("sürgős") || text.Contains("urgent") ? Urgency.Medium : Urgency.Low;
        TicketPriority priority = impact == BusinessImpact.Organization && urgency == Urgency.High ? TicketPriority.Critical
            : (impact == BusinessImpact.Organization && urgency == Urgency.Medium) || (impact == BusinessImpact.Department && urgency == Urgency.High) ? TicketPriority.High
            : impact != BusinessImpact.Individual || urgency == Urgency.High ? TicketPriority.Medium : TicketPriority.Low;
        bool review = category == TicketCategory.Other || category == TicketCategory.ItSecurity;
        AiAssessment result = new(category, priority, impact, urgency, title.Trim(),
            "Az IT csapat ellenőrizze az érintett szolgáltatást és a kapcsolódó eszközöket.",
            $"Üzleti hatás: {impact}; sürgősség: {urgency}.", review);
        return Task.FromResult(result);
    }
}
