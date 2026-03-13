using CreditCardVerifier.Application.Contracts;
using MassTransit;

namespace CreditCardVerifier.Consumer.Consumers;

public sealed partial class CardRegisteredIntegrationEventConsumer : IConsumer<CardRegisteredIntegrationEvent>
{
    private readonly ILogger<CardRegisteredIntegrationEventConsumer> _logger;

    public CardRegisteredIntegrationEventConsumer(ILogger<CardRegisteredIntegrationEventConsumer> logger)
    {
        _logger = logger;
    }

    public Task Consume(ConsumeContext<CardRegisteredIntegrationEvent> context)
    {
        LogMessages.CardRegisteredIntegrationEventConsumed(
            _logger,
            context.Message.CardId,
            context.Message.Brand,
            context.Message.Bin,
            context.Message.Last4);

        return Task.CompletedTask;
    }

    private static partial class LogMessages
    {
        [LoggerMessage(
            EventId = 1,
            Level = LogLevel.Information,
            Message = "CardRegisteredIntegrationEvent consumed. CardId: {CardId}, Brand: {Brand}, Bin: {Bin}, Last4: {Last4}.")]
        public static partial void CardRegisteredIntegrationEventConsumed(
            ILogger logger,
            Guid cardId,
            string brand,
            string bin,
            string last4);
    }
}
