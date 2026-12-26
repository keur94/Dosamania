using Microsoft.Extensions.Options;
using DosamaniaApi.Options;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class TableAutoReleaseHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TableAutoReleaseHostedService> _logger;
    private readonly PosOptions _posOptions;

    public TableAutoReleaseHostedService(
        IServiceProvider serviceProvider,
        ILogger<TableAutoReleaseHostedService> logger,
        IOptions<PosOptions> posOptions)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _posOptions = posOptions.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var checkInterval = TimeSpan.FromMinutes(Math.Max(1, _posOptions.TableCleanupCheckIntervalMinutes));
        _logger.LogInformation(
            "TableAutoReleaseHostedService started. Monitoring tables not billed for {TimeoutHours}+ hours (interval: {IntervalMinutes}m).",
            _posOptions.StaleTableTimeoutHours,
            checkInterval.TotalMinutes);

        using var timer = new PeriodicTimer(checkInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var cleanupService = scope.ServiceProvider.GetRequiredService<ITableCleanupService>();
                await cleanupService.ReleaseStaleUnbilledTablesAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error occurred during periodic table auto-release cleanup.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
