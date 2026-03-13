using CreditCardVerifier.Domain.Monitoring;

namespace CreditCardVerifier.Application.Abstractions.Persistence;

public interface IMonitoringEventRecorder
{
    Task QueueAsync(MonitoringEvent monitoringEvent, CancellationToken cancellationToken);

    Task RecordAsync(MonitoringEvent monitoringEvent, CancellationToken cancellationToken);
}
