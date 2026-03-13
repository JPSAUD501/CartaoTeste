namespace CreditCardVerifier.Domain.Cards;

public sealed record CardValidationFailure(string Code, string Message)
{
    public static CardValidationFailure InvalidFormat() =>
        new("card.invalid_format", "O numero do cartao deve conter apenas digitos, espacos ou hifens.");

    public static CardValidationFailure UnsupportedBrand() =>
        new("card.unsupported_brand", "A bandeira do cartao nao e suportada.");

    public static CardValidationFailure InvalidLength(CardBrand brand, IReadOnlyCollection<int> allowedLengths) =>
        new(
            "card.invalid_length",
            $"O comprimento informado nao e valido para {brand.ToDisplayName()}. Tamanhos aceitos: {string.Join(" ou ", allowedLengths)}.");

    public static CardValidationFailure InvalidChecksum(CardBrand brand) =>
        new("card.invalid_checksum", $"O numero informado nao passou na validacao de Luhn para {brand.ToDisplayName()}.");
}
