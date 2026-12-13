using System.ComponentModel.DataAnnotations;
using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.Security;

namespace Eatrend.Helpdesk.Api.DTOs;

public sealed record CreateTicketRequest(
    [Required, StringLength(100)] string ReporterName,
    [Required, EmailAddress, StringLength(254)] string ReporterEmail,
    [Required, StringLength(100)] string Location,
    [Required, StringLength(150)] string Title,
    [Required, StringLength(4000)] string Description,
    [Required, StringLength(100)] string IdempotencyKey);

public sealed record AiAssessment(
    TicketCategory Category,
    TicketPriority Priority,
    BusinessImpact BusinessImpact,
    Urgency Urgency,
    string Summary,
    string SuggestedSolution,
    string PriorityReason,
    bool RequiresHumanReview);

public sealed record TicketResponse(
    Guid Id, string Title, TicketCategory? Category, TicketPriority? Priority,
    BusinessImpact? BusinessImpact, Urgency? Urgency, string? Summary,
    string? SuggestedSolution, string? PriorityReason, bool RequiresHumanReview,
    TicketStatus Status, TicketAnalysisProvider AnalysisProvider, string? ExternalTicketId, DateTimeOffset CreatedAt, NotificationStatus NotificationStatus, DateTimeOffset? NotificationUpdatedAt)
{
    public static TicketResponse From(Ticket ticket) => new(
        ticket.Id, InputSafety.ForDisplay(ticket.Title), ticket.Category, ticket.Priority, ticket.BusinessImpact,
        ticket.Urgency, ticket.AiSummary is null ? null : InputSafety.ForDisplay(ticket.AiSummary),
        ticket.SuggestedSolution is null ? null : InputSafety.ForDisplay(ticket.SuggestedSolution),
        ticket.PriorityReason is null ? null : InputSafety.ForDisplay(ticket.PriorityReason),
        ticket.RequiresHumanReview, ticket.Status, ticket.AnalysisProvider, ticket.ExternalTicketId, ticket.CreatedAt, ticket.NotificationStatus, ticket.NotificationUpdatedAt);
}

public sealed record TicketDetailResponse(
    Guid Id, string ReporterName, string ReporterEmail, string Location,
    string Title, string Description, TicketCategory? Category, TicketPriority? Priority,
    BusinessImpact? BusinessImpact, Urgency? Urgency, string? Summary,
    string? SuggestedSolution, string? PriorityReason, bool RequiresHumanReview,
    TicketStatus Status, TicketAnalysisProvider AnalysisProvider, string? ExternalTicketId, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, NotificationStatus NotificationStatus, DateTimeOffset? NotificationUpdatedAt)
{
    public static TicketDetailResponse From(Ticket ticket) => new(
        ticket.Id, ticket.ReporterName, ticket.ReporterEmail, ticket.Location,
        InputSafety.ForDisplay(ticket.Title), InputSafety.ForDisplay(ticket.Description), ticket.Category, ticket.Priority,
        ticket.BusinessImpact, ticket.Urgency,
        ticket.AiSummary is null ? null : InputSafety.ForDisplay(ticket.AiSummary),
        ticket.SuggestedSolution is null ? null : InputSafety.ForDisplay(ticket.SuggestedSolution),
        ticket.PriorityReason is null ? null : InputSafety.ForDisplay(ticket.PriorityReason),
        ticket.RequiresHumanReview, ticket.Status, ticket.AnalysisProvider,
        ticket.ExternalTicketId, ticket.CreatedAt, ticket.UpdatedAt, ticket.NotificationStatus, ticket.NotificationUpdatedAt);

}
