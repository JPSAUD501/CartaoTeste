using CreditCardVerifier.Application.Contracts;
using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Domain.Monitoring;
using MassTransit;

namespace CreditCardVerifier.IntegrationTests;

public sealed class TestCardRegisteredConsumer : IConsumer<CardRegisteredIntegrationEvent>
{
    private readonly TestIntegrationEventSink _sink;
    private readonly IMonitoringEventRecorder _monitoringEventRecorder;
    private readonly TimeProvider _timeProvider;

    public TestCardRegisteredConsumer(
        TestIntegrationEventSink sink,
        IMonitoringEventRecorder monitoringEventRecorder,
        TimeProvider timeProvider)
    {
        _sink = sink;
        _monitoringEventRecorder = monitoringEventRecorder;
        _timeProvider = timeProvider;
    }

    public async Task Consume(ConsumeContext<CardRegisteredIntegrationEvent> context)
    {
        _sink.Add(context.Message);
        await _monitoringEventRecorder.RecordAsync(
            MonitoringEvent.Create(
                context.Message.TraceId,
                "Consumer",
                MonitoringStage.EventConsumed,
                MonitoringSeverity.Info,
                "Evento de cadastro consumido no ambiente de integracao.",
                _timeProvider.GetUtcNow().UtcDateTime,
                context.Message.CardId,
                context.Message.Brand,
                context.Message.MaskedCardNumber),
            context.CancellationToken);
    }
}
