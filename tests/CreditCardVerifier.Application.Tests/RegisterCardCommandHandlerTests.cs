using CreditCardVerifier.Application.Abstractions.Messaging;
using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Application.Contracts;
using CreditCardVerifier.Application.Features.Cards.RegisterCard;
using CreditCardVerifier.Domain.Cards;
using FluentAssertions;

namespace CreditCardVerifier.Application.Tests;

public sealed class RegisterCardCommandHandlerTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 13, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HandleShouldPersistAndPublishWhenCardIsValid()
    {
        var repository = new InMemoryCardRegistrationRepository();
        var publisher = new SpyIntegrationEventPublisher();
        var handler = new RegisterCardCommandHandler(repository, publisher, new FakeTimeProvider(FixedNow));

        var result = await handler.Handle(
            new RegisterCardCommand("4111111111111111", "Maria de Souza", new DateOnly(1990, 5, 20)),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        repository.SaveChangesCallCount.Should().Be(1);
        repository.RegisteredCards.Should().ContainSingle();
        repository.RegisteredCards.Single().MaskedCardNumber.Should().Be("411111******1111");
        publisher.PublishedMessages.Should().ContainSingle()
            .Which.Should().BeOfType<CardRegisteredIntegrationEvent>();
    }

    [Fact]
    public async Task HandleShouldNotPersistOrPublishWhenCardIsInvalid()
    {
        var repository = new InMemoryCardRegistrationRepository();
        var publisher = new SpyIntegrationEventPublisher();
        var handler = new RegisterCardCommandHandler(repository, publisher, new FakeTimeProvider(FixedNow));

        var result = await handler.Handle(
            new RegisterCardCommand("9111111111111111", "Maria de Souza", new DateOnly(1990, 5, 20)),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be("card.unsupported_brand");
        repository.RegisteredCards.Should().BeEmpty();
        repository.SaveChangesCallCount.Should().Be(0);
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
