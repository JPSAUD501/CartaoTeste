using CreditCardVerifier.Application.Contracts;
using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Domain.Monitoring;
using MassTransit;

namespace CreditCardVerifier.Consumer.Consumers;

public sealed partial class CardRegisteredIntegrationEventConsumer : IConsumer<CardRegisteredIntegrationEvent>
{
    private readonly ILogger<CardRegisteredIntegrationEventConsumer> _logger;
    private readonly IMonitoringEventRecorder _monitoringEventRecorder;
    private readonly TimeProvider _timeProvider;

    public CardRegisteredIntegrationEventConsumer(
        ILogger<CardRegisteredIntegrationEventConsumer> logger,
        IMonitoringEventRecorder monitoringEventRecorder,
        TimeProvider timeProvider)
    {
        _logger = logger;
        _monitoringEventRecorder = monitoringEventRecorder;
        _timeProvider = timeProvider;
    }

    public async Task Consume(ConsumeContext<CardRegisteredIntegrationEvent> context)
    {
        LogMessages.CardRegisteredIntegrationEventConsumed(
            _logger,
            context.Message.CardId,
            context.Message.Brand,
            context.Message.Bin,
            context.Message.Last4);

        await _monitoringEventRecorder.RecordAsync(
            MonitoringEvent.Create(
                context.Message.TraceId,
                "Consumer",
                MonitoringStage.EventConsumed,
                MonitoringSeverity.Info,
                "Evento de cadastro consumido pelo worker de monitoramento.",
                _timeProvider.GetUtcNow().UtcDateTime,
                context.Message.CardId,
                context.Message.Brand,
                context.Message.MaskedCardNumber),
            context.CancellationToken);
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
