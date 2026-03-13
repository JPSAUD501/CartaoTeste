namespace CreditCardVerifier.Api.Contracts;

public sealed record RegisterCardSuccessResponse(
    Guid Id,
    string Brand,
    string MaskedCardNumber,
    DateTime CreatedAtUtc);
