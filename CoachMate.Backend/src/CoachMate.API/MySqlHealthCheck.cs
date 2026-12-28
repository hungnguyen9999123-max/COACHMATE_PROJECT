using CoachMate.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

public sealed class MySqlHealthCheck(ApplicationDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("MySQL is reachable.")
                : HealthCheckResult.Unhealthy("MySQL is not reachable.");
        }
        catch
        {
            return HealthCheckResult.Unhealthy("MySQL is not reachable.");
        }
    }
}
