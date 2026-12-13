using System.Net;
using Eatrend.Helpdesk.Api.Models;
using MailKit.Net.Smtp;
using MimeKit;

namespace Eatrend.Helpdesk.Api.Services.Notifications;

public sealed class MailpitNotifier(IConfiguration configuration, ILogger<MailpitNotifier> logger)
{
    public async Task SendAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        if (ticket.Status != TicketStatus.Created || string.IsNullOrWhiteSpace(ticket.ExternalTicketId)) return;
        string? host = configuration["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host)) { ticket.NotificationStatus = NotificationStatus.Skipped; ticket.NotificationUpdatedAt = DateTimeOffset.UtcNow; return; }
        int port = configuration.GetValue<int?>("Smtp:Port") ?? 1025;
        try
        {
            MimeMessage message = BuildMessage(ticket);
            using SmtpClient client = new() { Timeout = 5000 };
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            await client.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.None, timeout.Token);
            await client.SendAsync(message, timeout.Token);
            await client.DisconnectAsync(true, timeout.Token);
            ticket.NotificationStatus = NotificationStatus.Sent;
            ticket.NotificationUpdatedAt = DateTimeOffset.UtcNow;
            logger.LogInformation("Notification delivered TicketId={TicketId} Status={Status}", ticket.Id, ticket.Status);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            ticket.NotificationStatus = NotificationStatus.Failed;
            ticket.NotificationUpdatedAt = DateTimeOffset.UtcNow;
            logger.LogWarning("Notification failed TicketId={TicketId} FailureType={FailureType}", ticket.Id, exception.GetType().Name);
        }
    }

    public MimeMessage BuildMessage(Ticket ticket)
    {
        MimeMessage message = new();
        message.From.Add(MailboxAddress.Parse(configuration["Smtp:From"] ?? "helpdesk@example.test"));
        message.To.Add(MailboxAddress.Parse(configuration["Smtp:To"] ?? "support@testtask.hu"));
        message.Subject = $"[Helpdesk demo] Ticket created: {ticket.ExternalTicketId}";
        string link = $"http://127.0.0.1:4200/tickets/{ticket.Id}";
        BodyBuilder body = new()
        {
            TextBody = $"Hello Support,\n\nA simulated TOPdesk ticket has been created.\n\nTicket: {ticket.ExternalTicketId}\nCategory: {ticket.Category}\nPriority: {ticket.Priority}\nAnalysis: {ticket.AnalysisProvider}\nStatus: {ticket.Status}\n\nDetails: {link}\n\nLocal demonstration only. No live TOPdesk ticket was created.\nEatrend IT Helpdesk",
            HtmlBody = $"<html><body style='font-family:Arial,sans-serif;color:#203047'><h1>Helpdesk ticket created</h1><p>Hello Support,</p><p>A simulated TOPdesk ticket has been created.</p><table><tr><th align='left'>Ticket</th><td>{WebUtility.HtmlEncode(ticket.ExternalTicketId)}</td></tr><tr><th align='left'>Category</th><td>{ticket.Category}</td></tr><tr><th align='left'>Priority</th><td>{ticket.Priority}</td></tr><tr><th align='left'>Analysis</th><td>{ticket.AnalysisProvider}</td></tr><tr><th align='left'>Status</th><td>{ticket.Status}</td></tr></table><p><a href='{link}'>View ticket details</a></p><p>Local demonstration only. No live TOPdesk ticket was created.</p><p>Eatrend IT Helpdesk</p></body></html>",
        };
        message.Body = body.ToMessageBody();
        return message;
    }
}