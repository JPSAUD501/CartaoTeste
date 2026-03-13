namespace CreditCardVerifier.Application.Contracts;

public sealed record CardRegisteredIntegrationEvent(
    Guid CardId,
    string Brand,
    string Bin,
    string Last4,
    string MaskedCardNumber,
    string CardholderName,
    string TraceId,
    DateTime OccurredAtUtc);
