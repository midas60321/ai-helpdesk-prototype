using Eatrend.Helpdesk.Api.DTOs;
using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eatrend.Helpdesk.Tests;

public sealed class CloudflareAssessmentTests
{
    [Theory]
    [InlineData("not-json")]
    [InlineData("{\"category\":\"Network\"}")]
    public async Task InvalidOrIncompleteJsonIsRejected(string content)
    {
        string envelope = System.Text.Json.JsonSerializer.Serialize(new
        {
            choices = new[] { new { message = new { content } } },
        });
        HttpClient http = new(new ResponseHandler(envelope));
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Cloudflare:ApiKey"] = "fictional-key", ["Cloudflare:AccountId"] = new string('a', 32),
        }).Build();
        CloudflareAnalyzer analyzer = new(http, configuration, NullLogger<CloudflareAnalyzer>.Instance);
        await Assert.ThrowsAnyAsync<Exception>(() => analyzer.AnalyzeAsync("Test", "Test", CancellationToken.None));
    }

    [Fact]
    public async Task JsonInsideMarkdownFenceCanBeValidated()
    {
        string assessment = "{\"category\":\"Network\",\"priority\":\"High\",\"businessImpact\":\"Department\",\"urgency\":\"High\",\"summary\":\"Hálózati hiba\",\"suggestedSolution\":\"Kapcsolat ellenőrzése\",\"priorityReason\":\"Osztályszintű leállás\",\"requiresHumanReview\":false}";
        string envelope = System.Text.Json.JsonSerializer.Serialize(new { choices = new[] { new { message = new { content = $"```json\n{assessment}\n```" } } } });
        HttpClient http = new(new ResponseHandler(envelope));
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Cloudflare:ApiKey"] = "fictional-key", ["Cloudflare:AccountId"] = new string('a', 32),
        }).Build();
        AiAssessment result = await new CloudflareAnalyzer(http, configuration, NullLogger<CloudflareAnalyzer>.Instance).AnalyzeAsync("Hálózati hiba", "Osztályszintű kiesés", CancellationToken.None);
        Assert.Equal(TicketPriority.High, result.Priority);
    }

    [Theory]
    [InlineData("{\"category\":\"Unknown\",\"priority\":\"Low\",\"businessImpact\":\"Individual\",\"urgency\":\"Low\",\"summary\":\"x\",\"suggestedSolution\":\"x\",\"priorityReason\":\"x\",\"requiresHumanReview\":false}")]
    [InlineData("{\"category\":\"Network\",\"priority\":\"Low\",\"businessImpact\":\"Individual\",\"urgency\":\"Low\",\"summary\":\"x\",\"suggestedSolution\":\"x\",\"priorityReason\":\"x\",\"requiresHumanReview\":\"false\"}")]
    public async Task InvalidEnumOrFieldTypesAreRejected(string content)
    {
        string envelope = System.Text.Json.JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } });
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Cloudflare:ApiKey"] = "fictional-key", ["Cloudflare:AccountId"] = new string('a', 32) }).Build();
        CloudflareAnalyzer analyzer = new(new HttpClient(new ResponseHandler(envelope)), configuration, NullLogger<CloudflareAnalyzer>.Instance);
        await Assert.ThrowsAnyAsync<Exception>(() => analyzer.AnalyzeAsync("Test", "Issue", CancellationToken.None));
    }

    private sealed class ResponseHandler(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = new(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(body),
            };
            return Task.FromResult(response);
        }
    }
}
