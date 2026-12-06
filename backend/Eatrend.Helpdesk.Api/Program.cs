using Eatrend.Helpdesk.Api.Data;
using Eatrend.Helpdesk.Api.Services.AI;
using Eatrend.Helpdesk.Api.Services.Tickets;
using Eatrend.Helpdesk.Api.Services.Notifications;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<HelpdeskDbContext>(options => options.UseSqlite("Data Source=helpdesk.db"));
if (string.Equals(builder.Configuration["AI:Provider"], "OpenAI", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddHttpClient<IAiAnalyzer, OpenAiAnalyzer>(client => client.Timeout = TimeSpan.FromSeconds(15));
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
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
using (IServiceScope scope = app.Services.CreateScope())
{
    HelpdeskDbContext db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
    db.Database.EnsureCreated();
}
app.Run();
