using Eatrend.Helpdesk.Api.Models;
using MailKit.Net.Smtp;
using MimeKit;

namespace Eatrend.Helpdesk.Api.Services.Notifications;

public sealed class MailpitNotifier(IConfiguration configuration, ILogger<MailpitNotifier> logger)
{
    public async Task SendAsync(Ticket ticket, CancellationToken cancellationToken)
    {
        string? host = configuration["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host)) return;
        int port = int.TryParse(configuration["Smtp:Port"], out int configuredPort) ? configuredPort : 1025;
        MimeMessage message = new();
        message.From.Add(MailboxAddress.Parse(configuration["Smtp:From"] ?? "helpdesk@example.test"));
        message.To.Add(MailboxAddress.Parse(ticket.ReporterEmail));
        message.Subject = $"Helpdesk bejelentés: {ticket.ExternalTicketId ?? ticket.Id.ToString()}";
        message.Body = new TextPart("plain") { Text = $"A bejelentést rögzítettük. Státusz: {ticket.Status}. Emberi ellenőrzés: {(ticket.RequiresHumanReview ? "igen" : "nem")}." };
        using SmtpClient client = new();
        try
        {
            await client.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.None, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
            logger.LogInformation("Notification delivered for ticket {TicketId}", ticket.Id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning("Notification failed for ticket {TicketId}: {FailureType}", ticket.Id, exception.GetType().Name);
        }
    }
}
