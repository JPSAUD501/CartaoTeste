namespace CreditCardVerifier.Api.Contracts;

public sealed record RegisterCardRequest(
    string CardNumber,
    string CardholderName,
    DateOnly BirthDate);
