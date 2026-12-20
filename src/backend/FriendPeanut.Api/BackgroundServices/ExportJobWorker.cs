using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Reports;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FriendPeanut.Api.BackgroundServices;

public sealed class ExportJobWorker : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    private const int BatchSize = 10;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExportJobWorker> _logger;

    public ExportJobWorker(IServiceScopeFactory scopeFactory, ILogger<ExportJobWorker> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ExportJobWorker started. PollInterval={PollIntervalSeconds}s BatchSize={BatchSize}", PollInterval.TotalSeconds, BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ExportJobWorker loop iteration failed.");
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation("ExportJobWorker stopping.");
    }

    private async Task ProcessOnceAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var executor = scope.ServiceProvider.GetRequiredService<IExportJobExecutionService>();
        var processed = await executor.ProcessPendingAsync(BatchSize, ct);
        if (processed > 0)
        {
            _logger.LogInformation("ExportJobWorker processed {Count} export job(s).", processed);
        }
    }
}
