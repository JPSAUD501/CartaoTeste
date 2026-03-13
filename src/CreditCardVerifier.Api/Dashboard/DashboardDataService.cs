using CreditCardVerifier.Api.Contracts;
using CreditCardVerifier.Domain.Cards;
using CreditCardVerifier.Domain.Monitoring;
using CreditCardVerifier.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditCardVerifier.Api.Dashboard;

public sealed class DashboardDataService
{
    private readonly CardRegistrationDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public DashboardDataService(CardRegistrationDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<DashboardSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var registeredCards = await _dbContext.RegisteredCards.CountAsync(cancellationToken);
        var successfulRegistrations = await _dbContext.MonitoringEvents
            .CountAsync(monitoringEvent => monitoringEvent.Stage == MonitoringStage.CardPersisted, cancellationToken);
        var rejectedRequests = await _dbContext.MonitoringEvents
            .CountAsync(
                monitoringEvent =>
                    monitoringEvent.Stage == MonitoringStage.PayloadRejected ||
                    monitoringEvent.Stage == MonitoringStage.BusinessRejected,
                cancellationToken);
        var publishedEvents = await _dbContext.MonitoringEvents
            .CountAsync(monitoringEvent => monitoringEvent.Stage == MonitoringStage.EventPublished, cancellationToken);
        var consumedEvents = await _dbContext.MonitoringEvents
            .CountAsync(monitoringEvent => monitoringEvent.Stage == MonitoringStage.EventConsumed, cancellationToken);

        return new DashboardSummaryResponse(
            registeredCards,
            successfulRegistrations,
            rejectedRequests,
            publishedEvents,
            consumedEvents,
            _timeProvider.GetUtcNow().UtcDateTime);
    }

    public Task<List<DashboardRegisteredCardResponse>> GetLatestCardsAsync(int take, CancellationToken cancellationToken) =>
        GetLatestCardsCoreAsync(take, cancellationToken);

    public Task<List<MonitoringEventResponse>> GetLatestEventsAsync(int take, CancellationToken cancellationToken) =>
        GetLatestEventsCoreAsync(take, cancellationToken);

    public Task<long> GetLatestEventIdAsync(CancellationToken cancellationToken) =>
        _dbContext.MonitoringEvents
            .AsNoTracking()
            .OrderByDescending(monitoringEvent => monitoringEvent.Id)
            .Select(monitoringEvent => monitoringEvent.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<List<DashboardRegisteredCardResponse>> GetLatestCardsCoreAsync(int take, CancellationToken cancellationToken)
    {
        var cards = await _dbContext.RegisteredCards
            .AsNoTracking()
            .OrderByDescending(card => card.CreatedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);

        return cards
            .Select(
                card => new DashboardRegisteredCardResponse(
                    card.Id,
                    card.Brand.ToDisplayName(),
                    card.MaskedCardNumber,
                    card.CardholderName,
                    card.CreatedAtUtc))
            .ToList();
    }

    private async Task<List<MonitoringEventResponse>> GetLatestEventsCoreAsync(int take, CancellationToken cancellationToken)
    {
        var events = await _dbContext.MonitoringEvents
            .AsNoTracking()
            .OrderByDescending(monitoringEvent => monitoringEvent.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

        return events
            .Select(
                monitoringEvent => new MonitoringEventResponse(
                    monitoringEvent.Id,
                    monitoringEvent.TraceId,
                    monitoringEvent.Source,
                    monitoringEvent.Stage.ToToken(),
                    monitoringEvent.Severity.ToToken(),
                    monitoringEvent.CardId,
                    monitoringEvent.Brand,
                    monitoringEvent.MaskedCardNumber,
                    monitoringEvent.Message,
                    monitoringEvent.OccurredAtUtc))
            .ToList();
    }
}
