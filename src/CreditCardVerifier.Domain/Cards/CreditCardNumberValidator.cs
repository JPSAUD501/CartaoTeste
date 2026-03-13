namespace CreditCardVerifier.Domain.Cards;

public static class CreditCardNumberValidator
{
    public static CardValidationResult Validate(string rawCardNumber)
    {
        ArgumentNullException.ThrowIfNull(rawCardNumber);

        var normalizedNumber = Normalize(rawCardNumber);
        if (normalizedNumber.Any(character => !char.IsDigit(character)))
        {
            return CardValidationResult.Invalid(normalizedNumber, CardValidationFailure.InvalidFormat());
        }

        if (!CardBrandCatalog.TryGetByPrefix(normalizedNumber, out var specification))
        {
            return CardValidationResult.Invalid(normalizedNumber, CardValidationFailure.UnsupportedBrand());
        }

        if (!specification.AllowedLengths.Contains(normalizedNumber.Length))
        {
            return CardValidationResult.Invalid(
                normalizedNumber,
                CardValidationFailure.InvalidLength(specification.Brand, specification.AllowedLengths));
        }

        if (!LuhnValidator.IsValid(normalizedNumber))
        {
            return CardValidationResult.Invalid(
                normalizedNumber,
                CardValidationFailure.InvalidChecksum(specification.Brand));
        }

        return CardValidationResult.Success(normalizedNumber, specification.Brand);
    }

    public static string Normalize(string rawCardNumber) =>
        rawCardNumber.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Trim();
}
