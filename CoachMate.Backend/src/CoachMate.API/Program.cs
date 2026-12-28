using CoachMate.Infrastructure;
using CoachMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var verifyDatabase = args.Contains("--verify-database");
var configurationArgs = args.Where(arg => arg != "--verify-database").ToArray();
var builder = WebApplication.CreateBuilder(configurationArgs);
builder.AddLocalEnvironmentFile(configurationArgs);
if (verifyDatabase)
    builder.Logging.ClearProviders();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<MySqlHealthCheck>("mysql", tags: ["ready"]);
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (verifyDatabase)
{
    Environment.ExitCode = await DatabaseVerification.RunAsync(app.Services);
    return;
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready");
app.UseAuthorization();
app.MapControllers();

app.Run();
