using System.Text.Json;
using System.Text.Json.Serialization;
using Eatrend.Helpdesk.Api.Data;
using Eatrend.Helpdesk.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Eatrend.Helpdesk.Api.Services.Tickets;

public sealed record PriorityMatrix([property: JsonRequired] TicketPriority[] Priorities,
    [property: JsonRequired] bool AutoApprovePhysicalIncidents)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false, namingPolicy: null) },
    };

    public static PriorityMatrix Default => new(
        (from BusinessImpact impact in Enum.GetValues<BusinessImpact>()
         from Urgency urgency in Enum.GetValues<Urgency>()
         select PriorityPolicy.Recommend(impact, urgency)).ToArray(), true);

    public bool IsValid() => Priorities is { Length: 9 } && Priorities.All(Enum.IsDefined);

    public TicketPriority Recommend(BusinessImpact impact, Urgency urgency) =>
        Priorities[(int)impact * 3 + (int)urgency];

    public string BuildPrompt() => "Priority matrix (use these exact values): " + string.Join("; ",
        from BusinessImpact impact in Enum.GetValues<BusinessImpact>()
        from Urgency urgency in Enum.GetValues<Urgency>()
        select $"{impact}+{urgency}={Recommend(impact, urgency)}") + ". Explain any exceptional deviation.";

    public static async Task<PriorityMatrix> LoadAsync(HelpdeskDbContext db, CancellationToken cancellationToken)
    {
        string? json = await db.PriorityMatrixSettings.Where(setting => setting.Id == 1)
            .Select(setting => setting.Json).SingleOrDefaultAsync(cancellationToken);
        return json is null ? Default : JsonSerializer.Deserialize<PriorityMatrix>(json, JsonOptions)!;
    }

    public Task<int> SaveAsync(HelpdeskDbContext db, CancellationToken cancellationToken)
    {
        string json = JsonSerializer.Serialize(this, JsonOptions);
        return db.Database.ExecuteSqlAsync($"""
            INSERT INTO PriorityMatrixSettings (Id, Json) VALUES (1, {json})
            ON CONFLICT(Id) DO UPDATE SET Json = excluded.Json
            """, cancellationToken);
    }
}
