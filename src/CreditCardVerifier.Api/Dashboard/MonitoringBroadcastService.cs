using CreditCardVerifier.Api.Contracts;
using CreditCardVerifier.Domain.Monitoring;
using CreditCardVerifier.Infrastructure.Persistence;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CreditCardVerifier.Api.Dashboard;

public sealed partial class MonitoringBroadcastService : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromMilliseconds(750);

    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IHubContext<MonitoringHub> _hubContext;
    private readonly ILogger<MonitoringBroadcastService> _logger;

    public MonitoringBroadcastService(
        IServiceScopeFactory serviceScopeFactory,
        IHubContext<MonitoringHub> hubContext,
        ILogger<MonitoringBroadcastService> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        long lastSeenId;

        await using (var startupScope = _serviceScopeFactory.CreateAsyncScope())
        {
            var dashboardDataService = startupScope.ServiceProvider.GetRequiredService<DashboardDataService>();
            lastSeenId = await dashboardDataService.GetLatestEventIdAsync(stoppingToken);
        }

        using var timer = new PeriodicTimer(PollingInterval);

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<CardRegistrationDbContext>();
                var dashboardDataService = scope.ServiceProvider.GetRequiredService<DashboardDataService>();

                var events = await dbContext.MonitoringEvents
                    .AsNoTracking()
                    .Where(monitoringEvent => monitoringEvent.Id > lastSeenId)
                    .OrderBy(monitoringEvent => monitoringEvent.Id)
                    .ToListAsync(stoppingToken);

                if (events.Count == 0)
                {
                    continue;
                }

                lastSeenId = events[^1].Id;

                foreach (var monitoringEvent in events)
                {
                    await _hubContext.Clients.All.SendAsync(
                        "monitoring-event",
                        new MonitoringEventResponse(
                            monitoringEvent.Id,
                            monitoringEvent.TraceId,
                            monitoringEvent.Source,
                            monitoringEvent.Stage.ToToken(),
                            monitoringEvent.Severity.ToToken(),
                            monitoringEvent.CardId,
                            monitoringEvent.Brand,
                            monitoringEvent.MaskedCardNumber,
                            monitoringEvent.Message,
                            monitoringEvent.OccurredAtUtc),
                        stoppingToken);
                }

                var summary = await dashboardDataService.GetSummaryAsync(stoppingToken);
                await _hubContext.Clients.All.SendAsync("summary-updated", summary, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                LogMessages.BroadcastLoopFailed(_logger, exception);
            }
        }
    }

    private static partial class LogMessages
    {
        [LoggerMessage(
            EventId = 1,
            Level = LogLevel.Warning,
            Message = "Monitoring broadcast loop failed and will retry on the next cycle.")]
        public static partial void BroadcastLoopFailed(ILogger logger, Exception exception);
    }
}
