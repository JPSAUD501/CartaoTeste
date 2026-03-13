using CreditCardVerifier.Application.Contracts;
using MassTransit;

namespace CreditCardVerifier.IntegrationTests;

public sealed class TestCardRegisteredConsumer : IConsumer<CardRegisteredIntegrationEvent>
{
    private readonly TestIntegrationEventSink _sink;

    public TestCardRegisteredConsumer(TestIntegrationEventSink sink)
    {
        _sink = sink;
    }

    public Task Consume(ConsumeContext<CardRegisteredIntegrationEvent> context)
    {
        _sink.Add(context.Message);
        return Task.CompletedTask;
    }
}
