using DosamaniaApi.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DosamaniaApi.Health;

/// <summary>
/// Verifies connectivity to the Dosamania SQL Server database.
/// </summary>
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly DosamaniaDbContext _db;

    public DatabaseHealthCheck(DosamaniaDbContext db)
    {
        _db = db;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _db.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database connection succeeded.")
                : HealthCheckResult.Unhealthy("Database connection failed.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection failed.", ex);
        }
    }
}
