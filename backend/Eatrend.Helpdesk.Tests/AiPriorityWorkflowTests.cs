using System.Net;
using System.Net.Http.Json;
using Eatrend.Helpdesk.Api.Data;
using Eatrend.Helpdesk.Api.DTOs;
using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.AI;
using Eatrend.Helpdesk.Api.Services.Notifications;
using Eatrend.Helpdesk.Api.Services.Tickets;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eatrend.Helpdesk.Tests;

public sealed class AiPriorityWorkflowTests
{
    [Theory]
    [InlineData(false, TicketStatus.Created)]
    [InlineData(true, TicketStatus.NeedsHumanReview)]
    public async Task AiPriorityWinsAndOnlyIndependentReviewFlagPreventsCreation(bool review, TicketStatus expectedStatus)
    {
        await using SqliteConnection connection = new("Data Source=:memory:");
        await connection.OpenAsync();
        DbContextOptions<HelpdeskDbContext> options = new DbContextOptionsBuilder<HelpdeskDbContext>().UseSqlite(connection).Options;
        await using HelpdeskDbContext db = new(options);
        await db.Database.EnsureCreatedAsync();
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Cloudflare:AccountId"] = new string('a', 32), ["Cloudflare:ApiKey"] = "fictional-token",
        }).Build();
        string assessment = $$"""{"category":"Hardware","priority":"High","businessImpact":"Individual","urgency":"High","summary":"Printer fault","suggestedSolution":"Check the printer.","priorityReason":"A time-sensitive dispatch has no workaround.","requiresHumanReview":{{(review ? "true" : "false")}}}""";
        using HttpClient ai = new(new ResponseHandler(new { choices = new[] { new { message = new { content = assessment } } } }));
        using HttpClient topdesk = new(new ResponseHandler(new { id = "HD-DEMO" })) { BaseAddress = new Uri("http://localhost/") };
        TicketWorkflow workflow = new(db, new CloudflareAnalyzer(ai, config, NullLogger<CloudflareAnalyzer>.Instance),
            new MockTopdeskClient(topdesk), new MailpitNotifier(config, NullLogger<MailpitNotifier>.Instance), NullLogger<TicketWorkflow>.Instance);
        CreateTicketRequest request = new("Demo User", "demo@example.test", "Demo", "Printer fault",
            "A time-sensitive dispatch has no workaround.", Guid.NewGuid().ToString());

        (Ticket ticket, _) = await workflow.SubmitAsync(request, CancellationToken.None);

        Assert.Equal(expectedStatus, ticket.Status);
        Assert.Equal(TicketPriority.High, ticket.Priority);
        Assert.Contains("A time-sensitive dispatch has no workaround.", ticket.PriorityReason);
        Assert.Contains("AI priority: High. Matrix recommendation: Medium.", ticket.PriorityReason);
        Assert.Equal(review ? null : "HD-DEMO", ticket.ExternalTicketId);
    }

    private sealed class ResponseHandler(object body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });
    }
}
