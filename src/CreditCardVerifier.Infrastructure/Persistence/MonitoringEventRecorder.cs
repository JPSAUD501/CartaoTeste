using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Domain.Monitoring;

namespace CreditCardVerifier.Infrastructure.Persistence;

public sealed class MonitoringEventRecorder : IMonitoringEventRecorder
{
    private readonly CardRegistrationDbContext _dbContext;

    public MonitoringEventRecorder(CardRegistrationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task QueueAsync(MonitoringEvent monitoringEvent, CancellationToken cancellationToken)
    {
        await _dbContext.MonitoringEvents.AddAsync(monitoringEvent, cancellationToken);
    }

    public async Task RecordAsync(MonitoringEvent monitoringEvent, CancellationToken cancellationToken)
    {
        await QueueAsync(monitoringEvent, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
