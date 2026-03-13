namespace CreditCardVerifier.Domain.Cards;

public static class CardBrandExtensions
{
    public static string ToDisplayName(this CardBrand brand) =>
        brand switch
        {
            CardBrand.Visa => "VISA",
            CardBrand.MasterCard => "MasterCard",
            CardBrand.Amex => "AMEX",
            CardBrand.Discover => "Discover",
            _ => throw new ArgumentOutOfRangeException(nameof(brand), brand, "Unsupported card brand.")
        };
}
