using Eatrend.Helpdesk.Api.Data;
using Eatrend.Helpdesk.Api.Services.AI;
using Eatrend.Helpdesk.Api.Services.Tickets;
using Eatrend.Helpdesk.Api.Services.Notifications;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("cloudflare.Local.json", optional: true, reloadOnChange: false);
builder.Configuration.AddEnvironmentVariables();
// Reuse the existing local OpenRouter credential without copying it into source.
builder.Configuration["PlanningAI:ApiKey"] ??= Environment.GetEnvironmentVariable("LEXIMENTOR_AI_API_KEY");
builder.Configuration["PlanningAI:Provider"] ??= "OpenRouter";
builder.Host.UseSerilog((_, _, logger) => logger
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Error)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .MinimumLevel.Override("System.Net.Http", LogEventLevel.Warning)
    .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}"));

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<HelpdeskDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Helpdesk") ?? "Data Source=helpdesk-demo.db"));
if (new[] { "OpenRouter", "Cloudflare" }.Contains(builder.Configuration["PlanningAI:Provider"], StringComparer.OrdinalIgnoreCase))
    builder.Services.AddHttpClient<IAiAnalyzer, OpenAiAnalyzer>(client =>
        client.Timeout = TimeSpan.FromSeconds(Math.Clamp(builder.Configuration.GetValue<int?>("PlanningAI:TimeoutSeconds") ?? 300, 1, 300)));
else
    builder.Services.AddScoped<IAiAnalyzer, MockAiAnalyzer>();
builder.Services.AddScoped<TicketWorkflow>();
builder.Services.AddHttpClient<MockTopdeskClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Topdesk:BaseUrl"] ?? "http://127.0.0.1:5099/");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddScoped<MailpitNotifier>();
builder.Services.AddCors(options => options.AddPolicy("frontend", policy => policy.WithOrigins("http://127.0.0.1:4200", "http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));

WebApplication app = builder.Build();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("frontend");
app.MapControllers();
app.MapGet("/api/health", (IConfiguration configuration) =>
{
    string provider = configuration["PlanningAI:Provider"] ?? "Mock";
    bool cloudflare = provider.Equals("Cloudflare", StringComparison.OrdinalIgnoreCase);
    bool configured = provider.Equals("Mock", StringComparison.OrdinalIgnoreCase) ||
        !string.IsNullOrWhiteSpace(configuration[cloudflare ? "Cloudflare:ApiKey" : "PlanningAI:ApiKey"]) &&
        (!cloudflare || !string.IsNullOrWhiteSpace(configuration["Cloudflare:AccountId"]));
    return Results.Ok(new { status = "ok", aiProvider = provider, aiConfigured = configured });
});
using (IServiceScope scope = app.Services.CreateScope())
{
    HelpdeskDbContext db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
    db.Database.EnsureCreated();
    int providerColumnCount = db.Database.SqlQueryRaw<int>(
        "SELECT COUNT(*) AS Value FROM pragma_table_info('Tickets') WHERE name = 'AnalysisProvider'").Single();
    if (providerColumnCount == 0)
        db.Database.ExecuteSqlRaw("ALTER TABLE \"Tickets\" ADD COLUMN \"AnalysisProvider\" INTEGER NOT NULL DEFAULT 0");
    foreach (string column in new[] { "NotificationStatus", "NotificationUpdatedAt" })
    {
        int count = db.Database.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM pragma_table_info('Tickets') WHERE name = {column}").Single();
        if (count == 0)
        {
            string statement = column == "NotificationStatus" ? "ALTER TABLE Tickets ADD COLUMN NotificationStatus INTEGER NOT NULL DEFAULT 0" : "ALTER TABLE Tickets ADD COLUMN NotificationUpdatedAt TEXT NULL";
            db.Database.ExecuteSqlRaw(statement);
        }
    }}
app.Run();
