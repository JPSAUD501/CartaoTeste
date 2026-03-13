namespace CreditCardVerifier.Domain.Cards;

public static class CardBrandCatalog
{
    private static readonly IReadOnlyList<CardBrandSpecification> Specifications =
    [
        new(
            CardBrand.Amex,
            [15],
            number => number.StartsWith("34", StringComparison.Ordinal) || number.StartsWith("37", StringComparison.Ordinal)),
        new(
            CardBrand.Discover,
            [16],
            number => number.StartsWith("6011", StringComparison.Ordinal)),
        new(
            CardBrand.MasterCard,
            [16],
            number =>
            {
                if (number.Length < 2)
                {
                    return false;
                }

                return int.TryParse(number[..2], out var prefix) && prefix is >= 51 and <= 55;
            }),
        new(
            CardBrand.Visa,
            [13, 16],
            number => number.StartsWith('4'))
    ];

    public static bool TryGetByPrefix(string cardNumber, out CardBrandSpecification specification)
    {
        var match = Specifications.FirstOrDefault(candidate => candidate.PrefixMatches(cardNumber));
        if (match is null)
        {
            specification = null!;
            return false;
        }

        specification = match;
        return true;
    }

    public sealed record CardBrandSpecification(
        CardBrand Brand,
        IReadOnlyCollection<int> AllowedLengths,
        Func<string, bool> PrefixMatches);
}
