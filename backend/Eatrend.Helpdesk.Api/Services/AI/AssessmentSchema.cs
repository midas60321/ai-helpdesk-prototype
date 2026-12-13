using System.Text.Json.Nodes;

namespace Eatrend.Helpdesk.Api.Services.AI;

internal static class AssessmentSchema
{
    internal static JsonObject Create()
    {
        JsonObject properties = new();
        properties["category"] = EnumProperty("Other", "Network", "Hardware", "AccessManagement", "ItSecurity", "Software");
        properties["priority"] = EnumProperty("Low", "Medium", "High", "Critical");
        properties["businessImpact"] = EnumProperty("Individual", "Department", "Organization");
        properties["urgency"] = EnumProperty("Low", "Medium", "High");
        properties["summary"] = new JsonObject { ["type"] = "string", ["maxLength"] = 300 };
        properties["suggestedSolution"] = new JsonObject { ["type"] = "string", ["maxLength"] = 1000 };
        properties["priorityReason"] = new JsonObject { ["type"] = "string", ["maxLength"] = 500 };
        properties["requiresHumanReview"] = new JsonObject { ["type"] = "boolean" };
        JsonArray required = new();
        foreach (string field in properties.Select(property => property.Key)) required.Add(field);
        return new JsonObject
        {
            ["type"] = "json_schema",
            ["json_schema"] = new JsonObject
            {
                ["name"] = "helpdesk_assessment", ["strict"] = true,
                ["schema"] = new JsonObject
                {
                    ["type"] = "object", ["properties"] = properties,
                    ["required"] = required, ["additionalProperties"] = false,
                },
            },
        };
    }

    private static JsonObject EnumProperty(params string[] values)
    {
        JsonArray allowed = new();
        foreach (string value in values) allowed.Add(value);
        return new JsonObject { ["type"] = "string", ["enum"] = allowed };
    }
}
