using HearingAssistant.API.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title       = "AI Hearing Device Support Assistant — API",
        Version     = "v1",
        Description = "REST API for the AI Hearing Device Support Assistant. " +
                      "Manages patient records, device telemetry, appointments, and support tickets. " +
                      "Consumed by the Python MCP server which connects Claude Desktop to live clinic data."
    });
    c.EnableAnnotations();
});

builder.Services.AddDbContext<HearingAssistantDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Default")
        ?? "Data Source=hearing-assistant.db"));

builder.Services.AddCors(o =>
    o.AddPolicy("Open", p =>
        p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

// Auto-create DB and seed on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HearingAssistantDbContext>();
    db.Database.EnsureCreated();
    HearingAssistantSeeder.Seed(db);
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "AI Hearing Device Support Assistant v1");
    c.RoutePrefix      = "swagger";
    c.DocumentTitle    = "AI Hearing Device Support Assistant — API";
    c.DefaultModelsExpandDepth(-1);
});
// Serve the demo page from the wwwroot folder (index.html)
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors("Open");
app.MapControllers();
app.Run();
