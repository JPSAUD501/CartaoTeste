using CreditCardVerifier.Application.Common;
using MediatR;

namespace CreditCardVerifier.Application.Features.Cards.RegisterCard;

public sealed record RegisterCardCommand(
    string CardNumber,
    string CardholderName,
    DateOnly BirthDate,
    string TraceId) : IRequest<Result<RegisterCardCommandResponse>>;

public sealed record RegisterCardCommandResponse(
    Guid Id,
    string Brand,
    string MaskedCardNumber,
    DateTime CreatedAtUtc);
