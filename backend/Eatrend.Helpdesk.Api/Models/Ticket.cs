namespace Eatrend.Helpdesk.Api.Models;

public enum TicketCategory { Other, Network, Hardware, AccessManagement, ItSecurity, Software }
public enum TicketPriority { Low = 1, Medium = 2, High = 3, Critical = 4 }
public enum BusinessImpact { Individual, Department, Organization }
public enum Urgency { Low, Medium, High }
public enum TicketStatus { Processing, Created, NeedsHumanReview, Failed }

public sealed class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ReporterName { get; set; } = string.Empty;
    public string ReporterEmail { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketCategory? Category { get; set; }
    public TicketPriority? Priority { get; set; }
    public BusinessImpact? BusinessImpact { get; set; }
    public Urgency? Urgency { get; set; }
    public string? AiSummary { get; set; }
    public string? SuggestedSolution { get; set; }
    public string? PriorityReason { get; set; }
    public bool RequiresHumanReview { get; set; }
    public TicketStatus Status { get; set; } = TicketStatus.Processing;
    public string? ExternalTicketId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
