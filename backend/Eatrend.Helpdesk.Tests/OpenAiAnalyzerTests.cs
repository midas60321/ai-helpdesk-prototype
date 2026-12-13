using System.Net;
using Eatrend.Helpdesk.Api.DTOs;
using Eatrend.Helpdesk.Api.Models;
using Eatrend.Helpdesk.Api.Services.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eatrend.Helpdesk.Tests;

public sealed class OpenAiAnalyzerTests
{
    [Fact]
    public async Task OpenRouterRequestUsesPrivacyRoutingAndRedactsInput()
    {
        string assessment = "{\"category\":\"Network\",\"priority\":\"High\",\"businessImpact\":\"Department\",\"urgency\":\"High\",\"summary\":\"Hálózati hiba\",\"suggestedSolution\":\"Kapcsolat ellenőrzése\",\"priorityReason\":\"Osztályszintű leállás\",\"requiresHumanReview\":false}";
        string envelope = System.Text.Json.JsonSerializer.Serialize(new { choices = new[] { new { message = new { content = assessment } } } });
        ResponseHandler handler = new(envelope);
        HttpClient http = new(handler);
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PlanningAI:ApiKey"] = "fictional-key",
            ["PlanningAI:Model"] = "openrouter/free",
            ["PlanningAI:DenyTraining"] = "true",
            ["PlanningAI:RequireFreeModel"] = "true",
        }).Build();
        OpenAiAnalyzer analyzer = new(http, configuration, NullLogger<OpenAiAnalyzer>.Instance);

        AiAssessment result = await analyzer.AnalyzeAsync("Hálózati hiba", "api_key=fictional-secret; értesítsd test@example.test címen", CancellationToken.None);

        Assert.Equal(TicketPriority.High, result.Priority);
        Assert.Equal("https://openrouter.ai/api/v1/chat/completions", handler.Url);
        Assert.Contains("\"data_collection\":\"deny\"", handler.RequestBody);
        Assert.Contains("\"type\":\"json_object\"", handler.RequestBody);
        Assert.DoesNotContain("\"temperature\"", handler.RequestBody);
        Assert.DoesNotContain("\"reasoning\"", handler.RequestBody);
        Assert.DoesNotContain("fictional-secret", handler.RequestBody);
        Assert.DoesNotContain("test@example.test", handler.RequestBody);
        Assert.Contains("**** (API-kulcs)", handler.RequestBody);
        using System.Text.Json.JsonDocument sent = System.Text.Json.JsonDocument.Parse(handler.RequestBody);
        string issue = sent.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!;
        Assert.Contains("**** (e-mail-cím)", issue);
    }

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
            ["PlanningAI:ApiKey"] = "fictional-key",
            ["PlanningAI:Model"] = "recursive/flint-v1.1:free",
        }).Build();
        OpenAiAnalyzer analyzer = new(http, configuration, NullLogger<OpenAiAnalyzer>.Instance);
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
            ["PlanningAI:ApiKey"] = "fictional-key",
            ["PlanningAI:Model"] = "recursive/flint-v1.1:free",
        }).Build();
        AiAssessment result = await new OpenAiAnalyzer(http, configuration, NullLogger<OpenAiAnalyzer>.Instance).AnalyzeAsync("Hálózati hiba", "Osztályszintű kiesés", CancellationToken.None);
        Assert.Equal(TicketPriority.High, result.Priority);
    }

    [Fact]
    public async Task RateLimitIsReturnedAsProviderErrorForWorkflowFallback()
    {
        ResponseHandler handler = new("{}", HttpStatusCode.TooManyRequests);
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PlanningAI:ApiKey"] = "fictional-key",
            ["PlanningAI:Model"] = "recursive/flint-v1.1:free",
        }).Build();
        OpenAiAnalyzer analyzer = new(new HttpClient(handler), configuration, NullLogger<OpenAiAnalyzer>.Instance);
        HttpRequestException exception = await Assert.ThrowsAsync<HttpRequestException>(() => analyzer.AnalyzeAsync("Test", "Issue", CancellationToken.None));
        Assert.Equal(HttpStatusCode.TooManyRequests, exception.StatusCode);
    }

    [Theory]
    [InlineData("{\"category\":\"Unknown\",\"priority\":\"Low\",\"businessImpact\":\"Individual\",\"urgency\":\"Low\",\"summary\":\"x\",\"suggestedSolution\":\"x\",\"priorityReason\":\"x\",\"requiresHumanReview\":false}")]
    [InlineData("{\"category\":\"Network\",\"priority\":\"Low\",\"businessImpact\":\"Individual\",\"urgency\":\"Low\",\"summary\":\"x\",\"suggestedSolution\":\"x\",\"priorityReason\":\"x\",\"requiresHumanReview\":\"false\"}")]
    public async Task InvalidEnumOrFieldTypesAreRejected(string content)
    {
        string envelope = System.Text.Json.JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } });
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PlanningAI:ApiKey"] = "fictional-key" }).Build();
        OpenAiAnalyzer analyzer = new(new HttpClient(new ResponseHandler(envelope)), configuration, NullLogger<OpenAiAnalyzer>.Instance);
        await Assert.ThrowsAnyAsync<Exception>(() => analyzer.AnalyzeAsync("Test", "Issue", CancellationToken.None));
    }

    private sealed class ResponseHandler(string body, HttpStatusCode statusCode = HttpStatusCode.OK) : HttpMessageHandler
    {
        public string? Url { get; private set; }
        public string RequestBody { get; private set; } = string.Empty;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri?.ToString();
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            HttpResponseMessage response = new(statusCode)
            {
                Content = new StringContent(body),
            };
            return response;
        }
    }
}
