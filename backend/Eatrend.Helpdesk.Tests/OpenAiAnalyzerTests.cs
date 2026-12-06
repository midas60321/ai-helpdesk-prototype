using System.Net;
using Eatrend.Helpdesk.Api.Services.AI;
using Microsoft.Extensions.Configuration;

namespace Eatrend.Helpdesk.Tests;

public sealed class OpenAiAnalyzerTests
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
            ["OpenAI:ApiKey"] = "fictional-key",
            ["OpenAI:Model"] = "fictional-model",
        }).Build();
        OpenAiAnalyzer analyzer = new(http, configuration);
        await Assert.ThrowsAnyAsync<Exception>(() => analyzer.AnalyzeAsync("Test", "Test", CancellationToken.None));
    }

    private sealed class ResponseHandler(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = new(HttpStatusCode.OK)
            {
                Content = new StringContent(body),
            };
            return Task.FromResult(response);
        }
    }
}
