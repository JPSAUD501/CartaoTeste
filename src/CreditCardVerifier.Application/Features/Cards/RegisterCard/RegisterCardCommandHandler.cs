using CreditCardVerifier.Application.Abstractions.Messaging;
using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Application.Common;
using CreditCardVerifier.Application.Contracts;
using CreditCardVerifier.Domain.Cards;
using MediatR;

namespace CreditCardVerifier.Application.Features.Cards.RegisterCard;

public sealed class RegisterCardCommandHandler
    : IRequestHandler<RegisterCardCommand, Result<RegisterCardCommandResponse>>
{
    private readonly ICardRegistrationRepository _repository;
    private readonly IIntegrationEventPublisher _integrationEventPublisher;
    private readonly TimeProvider _timeProvider;

    public RegisterCardCommandHandler(
        ICardRegistrationRepository repository,
        IIntegrationEventPublisher integrationEventPublisher,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _integrationEventPublisher = integrationEventPublisher;
        _timeProvider = timeProvider;
    }

    public async Task<Result<RegisterCardCommandResponse>> Handle(
        RegisterCardCommand request,
        CancellationToken cancellationToken)
    {
        var validationResult = CreditCardNumberValidator.Validate(request.CardNumber);
        if (!validationResult.IsValid)
        {
            return new Result<RegisterCardCommandResponse>(
                false,
                null,
                new OperationError(validationResult.Failure!.Code, validationResult.Failure.Message));
        }

        var createdAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var registeredCard = RegisteredCard.Create(
            validationResult.Brand!.Value,
            validationResult.NormalizedNumber,
            request.CardholderName,
            request.BirthDate,
            createdAtUtc);

        await _repository.AddAsync(registeredCard, cancellationToken);

        await _integrationEventPublisher.PublishAsync(
            new CardRegisteredIntegrationEvent(
                registeredCard.Id,
                registeredCard.Brand.ToDisplayName(),
                registeredCard.Bin,
                registeredCard.Last4,
                registeredCard.CardholderName,
                createdAtUtc),
            cancellationToken);

        await _repository.SaveChangesAsync(cancellationToken);

        return new Result<RegisterCardCommandResponse>(
            true,
            new RegisterCardCommandResponse(
                registeredCard.Id,
                registeredCard.Brand.ToDisplayName(),
                registeredCard.MaskedCardNumber,
                createdAtUtc),
            null);
    }
}
