using CreditCardVerifier.Application.Abstractions.Messaging;
using MassTransit;

namespace CreditCardVerifier.Infrastructure.Messaging;

public sealed class MassTransitIntegrationEventPublisher : IIntegrationEventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;

    public MassTransitIntegrationEventPublisher(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    public Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken)
        where TMessage : class =>
        _publishEndpoint.Publish(message, cancellationToken);
}
