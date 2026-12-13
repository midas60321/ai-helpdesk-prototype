using System.Text.RegularExpressions;
using Eatrend.Helpdesk.Api.DTOs;
using Eatrend.Helpdesk.Api.Models;

namespace Eatrend.Helpdesk.Api.Services.Tickets;

internal static partial class PhysicalIncidentRule
{
    public static bool Matches(string title, string description) =>
        Regex.Split($"{title}\n{description}", @"[.!?;,\r\n]+")
            .Any(clause => Incident().IsMatch(clause) && !Qualification().IsMatch(clause));

    public static AiAssessment Assess(bool autoApprove) => new(
        TicketCategory.Hardware, TicketPriority.Critical, BusinessImpact.Individual, Urgency.High,
        "Bejelentett fizikai incidens.", "Értesítsd a helyi incidensfelelőst.",
        "A fizikai incidens szabálya kritikus prioritást ad.", !autoApprove);

    [GeneratedRegex(@"\b(?:tűzeset\w*|kigyullad\w*|kiégett|füstöl\w*|fizikai (?:sérül\w*|kár\w*|károsod\w*)|személyi sérül\w*|megsérült\s+(?:valaki|egy\s+(?:ember|dolgozó))|(?:valaki|dolgozó)\s+megsérült|caught fire|fire broke out|fire in the (?:server room|data center)|physical (?:injury|damage)|(?:employee|person|someone) (?:was |is )?injured)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Incident();

    [GeneratedRegex(@"\b(?:nem|nincs|no|not|without|szimuláció\w*|gyakorlat\w*|próba\w*|drill|hypothetical|ha|megelőzés\w*|prevention)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Qualification();
}
