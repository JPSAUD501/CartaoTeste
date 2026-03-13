namespace CreditCardVerifier.Domain.Cards;

public sealed class CardValidationResult
{
    private CardValidationResult(
        bool isValid,
        string normalizedNumber,
        CardBrand? brand,
        CardValidationFailure? failure)
    {
        IsValid = isValid;
        NormalizedNumber = normalizedNumber;
        Brand = brand;
        Failure = failure;
    }

    public bool IsValid { get; }

    public string NormalizedNumber { get; }

    public CardBrand? Brand { get; }

    public CardValidationFailure? Failure { get; }

    public static CardValidationResult Success(string normalizedNumber, CardBrand brand) =>
        new(true, normalizedNumber, brand, null);

    public static CardValidationResult Invalid(string normalizedNumber, CardValidationFailure failure) =>
        new(false, normalizedNumber, null, failure);
}
