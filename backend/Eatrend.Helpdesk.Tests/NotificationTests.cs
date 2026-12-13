using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eatrend.Helpdesk.Tests;

public sealed class NotificationTests
{
    [Fact]
    public void TemplateTargetsConfiguredSupportWithoutRawReportOrReporterIdentity()
    {
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:To"] = "support@testtask.hu",
        }).Build();
        MailpitNotifier notifier = new(config, NullLogger<MailpitNotifier>.Instance);
        Ticket ticket = new() { Status = TicketStatus.Created, ExternalTicketId = "HD-DEMO", Category = TicketCategory.Network,
            Priority = TicketPriority.High, ReporterEmail = "private@example.test", Description = "fictional-secret", Title = "Sensitive report" };
        MimeKit.MimeMessage message = notifier.BuildMessage(ticket);
        Assert.Equal("support@testtask.hu", message.To.Mailboxes.Single().Address);
        Assert.Contains("HD-DEMO", message.TextBody);
        Assert.Contains("High", message.HtmlBody);
        Assert.DoesNotContain("fictional-secret", message.ToString());
        Assert.DoesNotContain("private@example.test", message.ToString());
        Assert.DoesNotContain("Sensitive report", message.ToString());
    }

    [Theory]
    [InlineData(TicketStatus.NeedsHumanReview)]
    [InlineData(TicketStatus.Rejected)]
    public async Task UncreatedTicketsSkipSmtp(TicketStatus status)
    {
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Smtp:Host"] = "invalid.invalid" }).Build();
        MailpitNotifier notifier = new(config, NullLogger<MailpitNotifier>.Instance);
        await notifier.SendAsync(new Ticket { Status = status }, CancellationToken.None);
    }
}