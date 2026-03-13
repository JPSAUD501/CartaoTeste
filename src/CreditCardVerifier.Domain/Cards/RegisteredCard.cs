namespace CreditCardVerifier.Domain.Cards;

public sealed class RegisteredCard
{
    private RegisteredCard()
    {
    }

    private RegisteredCard(
        Guid id,
        CardBrand brand,
        string bin,
        string last4,
        int length,
        string cardholderName,
        DateOnly birthDate,
        DateTime createdAtUtc)
    {
        Id = id;
        Brand = brand;
        Bin = bin;
        Last4 = last4;
        Length = length;
        CardholderName = cardholderName;
        BirthDate = birthDate;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public CardBrand Brand { get; private set; }

    public string Bin { get; private set; } = string.Empty;

    public string Last4 { get; private set; } = string.Empty;

    public int Length { get; private set; }

    public string CardholderName { get; private set; } = string.Empty;

    public DateOnly BirthDate { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public string MaskedCardNumber => $"{Bin}{new string('*', Math.Max(0, Length - 10))}{Last4}";

    public static RegisteredCard Create(
        CardBrand brand,
        string normalizedCardNumber,
        string cardholderName,
        DateOnly birthDate,
        DateTime createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedCardNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(cardholderName);

        return new RegisteredCard(
            Guid.NewGuid(),
            brand,
            normalizedCardNumber[..6],
            normalizedCardNumber[^4..],
            normalizedCardNumber.Length,
            cardholderName.Trim(),
            birthDate,
            createdAtUtc);
    }
}
