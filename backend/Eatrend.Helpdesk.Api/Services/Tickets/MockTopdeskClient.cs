using System.Net.Http.Json;

namespace Eatrend.Helpdesk.Api.Services.Tickets;

public sealed class MockTopdeskClient(HttpClient http)
{
    public async Task<string> CreateAsync(Guid ticketId, string summary, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await http.PostAsJsonAsync("api/mock-topdesk/tickets",
            new { ticketId, summary }, cancellationToken);
        response.EnsureSuccessStatusCode();
        MockTopdeskResponse? result = await response.Content.ReadFromJsonAsync<MockTopdeskResponse>(cancellationToken);
        return string.IsNullOrWhiteSpace(result?.Id) ? throw new InvalidOperationException("Invalid TOPdesk response") : result.Id;
    }

    private sealed record MockTopdeskResponse(string Id);
}
