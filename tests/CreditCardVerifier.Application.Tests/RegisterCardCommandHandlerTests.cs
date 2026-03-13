using CreditCardVerifier.Application.Abstractions.Messaging;
using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Application.Contracts;
using CreditCardVerifier.Application.Features.Cards.RegisterCard;
using CreditCardVerifier.Domain.Cards;
using CreditCardVerifier.Domain.Monitoring;
using FluentAssertions;

namespace CreditCardVerifier.Application.Tests;

public sealed class RegisterCardCommandHandlerTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 13, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HandleShouldPersistAndPublishWhenCardIsValid()
    {
        var repository = new InMemoryCardRegistrationRepository();
        var monitoringRecorder = new SpyMonitoringEventRecorder();
        var publisher = new SpyIntegrationEventPublisher();
        var handler = new RegisterCardCommandHandler(repository, monitoringRecorder, publisher, new FakeTimeProvider(FixedNow));

        var result = await handler.Handle(
            new RegisterCardCommand("4111111111111111", "Maria de Souza", new DateOnly(1990, 5, 20), "trace-123"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        repository.SaveChangesCallCount.Should().Be(1);
        repository.RegisteredCards.Should().ContainSingle();
        repository.RegisteredCards.Single().MaskedCardNumber.Should().Be("411111******1111");
        monitoringRecorder.QueuedEvents.Should().HaveCount(2);
        monitoringRecorder.QueuedEvents.Select(monitoringEvent => monitoringEvent.Stage)
            .Should().Contain([MonitoringStage.CardPersisted, MonitoringStage.EventPublished]);
        publisher.PublishedMessages.Should().ContainSingle()
            .Which.Should().BeOfType<CardRegisteredIntegrationEvent>();
    }

    [Fact]
    public async Task HandleShouldNotPersistOrPublishWhenCardIsInvalid()
    {
        var repository = new InMemoryCardRegistrationRepository();
        var monitoringRecorder = new SpyMonitoringEventRecorder();
        var publisher = new SpyIntegrationEventPublisher();
        var handler = new RegisterCardCommandHandler(repository, monitoringRecorder, publisher, new FakeTimeProvider(FixedNow));

        var result = await handler.Handle(
            new RegisterCardCommand("9111111111111111", "Maria de Souza", new DateOnly(1990, 5, 20), "trace-456"),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be("card.unsupported_brand");
        repository.RegisteredCards.Should().BeEmpty();
        repository.SaveChangesCallCount.Should().Be(0);
        monitoringRecorder.QueuedEvents.Should().BeEmpty();
        publisher.PublishedMessages.Should().BeEmpty();
    }

    private sealed class InMemoryCardRegistrationRepository : ICardRegistrationRepository
    {
        public List<RegisteredCard> RegisteredCards { get; } = [];

        public int SaveChangesCallCount { get; private set; }

        public Task AddAsync(RegisteredCard registeredCard, CancellationToken cancellationToken)
        {
            RegisteredCards.Add(registeredCard);
            return Task.CompletedTask;
        }

        public Task<RegisteredCard?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(RegisteredCards.SingleOrDefault(card => card.Id == id));

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveChangesCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class SpyIntegrationEventPublisher : IIntegrationEventPublisher
    {
        public List<object> PublishedMessages { get; } = [];

        public Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken)
            where TMessage : class
        {
            PublishedMessages.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class SpyMonitoringEventRecorder : IMonitoringEventRecorder
    {
        public List<MonitoringEvent> QueuedEvents { get; } = [];
        public List<MonitoringEvent> RecordedEvents { get; } = [];

        public Task QueueAsync(MonitoringEvent monitoringEvent, CancellationToken cancellationToken)
        {
            QueuedEvents.Add(monitoringEvent);
            return Task.CompletedTask;
        }

        public Task RecordAsync(MonitoringEvent monitoringEvent, CancellationToken cancellationToken)
        {
            RecordedEvents.Add(monitoringEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FakeTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
