using System.ComponentModel.DataAnnotations;
using Eatrend.Helpdesk.Api.Models;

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
    TicketStatus Status, string? ExternalTicketId, DateTimeOffset CreatedAt)
{
    public static TicketResponse From(Ticket ticket) => new(
        ticket.Id, ticket.Title, ticket.Category, ticket.Priority, ticket.BusinessImpact,
        ticket.Urgency, ticket.AiSummary, ticket.SuggestedSolution, ticket.PriorityReason,
        ticket.RequiresHumanReview, ticket.Status, ticket.ExternalTicketId, ticket.CreatedAt);
}
