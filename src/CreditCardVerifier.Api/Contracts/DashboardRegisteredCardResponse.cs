namespace CreditCardVerifier.Api.Contracts;

public sealed record DashboardRegisteredCardResponse(
    Guid Id,
    string Brand,
    string MaskedCardNumber,
    string CardholderName,
    DateTime CreatedAtUtc);
