using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ParqueSur.Shared.Infrastructure.Jobs;

/// <summary>
/// Ejecuta <typeparamref name="TJob"/> al arrancar (tras una breve espera) y después cada <see cref="Interval"/>, cada
/// vez en un scope nuevo. Un fallo se registra y no detiene el proceso: la próxima vuelta lo reintenta.
/// </summary>
internal sealed partial class RecurringJobService<TJob>(
    IServiceScopeFactory scopeFactory,
    ILogger<RecurringJobService<TJob>> logger,
    TimeSpan interval,
    TimeSpan startDelay) : BackgroundService
    where TJob : class, IRecurringJob
{
    public TimeSpan Interval { get; } = interval;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Que la API termine de arrancar antes de la primera vuelta
            await Task.Delay(startDelay, stoppingToken);
            using var timer = new PeriodicTimer(Interval);
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // La aplicación se está deteniendo
        }
    }

    internal async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var processed = await scope.ServiceProvider.GetRequiredService<TJob>().RunAsync(cancellationToken);
            if (processed > 0)
                LogJobRan(typeof(TJob).Name, processed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogJobFailed(typeof(TJob).Name, ex);
        }
    }

    [LoggerMessage(EventId = 12001, Level = LogLevel.Information, Message = "Job {Job} processed {Count} items")]
    private partial void LogJobRan(string job, int count);

    [LoggerMessage(EventId = 12002, Level = LogLevel.Error, Message = "Job {Job} failed")]
    private partial void LogJobFailed(string job, Exception exception);
}
