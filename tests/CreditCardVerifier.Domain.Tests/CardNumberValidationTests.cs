using CreditCardVerifier.Domain.Cards;
using FluentAssertions;

namespace CreditCardVerifier.Domain.Tests;

public sealed class CardNumberValidationTests
{
    [Theory]
    [InlineData("4111111111111111", true, CardBrand.Visa)]
    [InlineData("4111111111111", false, CardBrand.Visa)]
    [InlineData("4012888888881881", true, CardBrand.Visa)]
    [InlineData("378282246310005", true, CardBrand.Amex)]
    [InlineData("6011111111111117", true, CardBrand.Discover)]
    [InlineData("5105105105105100", true, CardBrand.MasterCard)]
    [InlineData("5105105105105106", false, CardBrand.MasterCard)]
    public void ValidateShouldMatchExpectedOutcomeForKnownCards(
        string cardNumber,
        bool expectedIsValid,
        CardBrand expectedBrand)
    {
        var result = CreditCardNumberValidator.Validate(cardNumber);

        result.Brand.Should().Be(expectedIsValid ? expectedBrand : null);
        result.IsValid.Should().Be(expectedIsValid);
    }

    [Fact]
    public void ValidateShouldRejectUnsupportedBrand()
    {
        var result = CreditCardNumberValidator.Validate("9111111111111111");

        result.IsValid.Should().BeFalse();
        result.Failure!.Code.Should().Be("card.unsupported_brand");
    }

    [Fact]
    public void ValidateShouldRejectNumbersWithInvalidCharacters()
    {
        var result = CreditCardNumberValidator.Validate("4111-1111-1111-111A");

        result.IsValid.Should().BeFalse();
        result.Failure!.Code.Should().Be("card.invalid_format");
    }

    [Fact]
    public void ValidateShouldAcceptFormattedNumbersWithSpacesAndHyphens()
    {
        var result = CreditCardNumberValidator.Validate("4111-1111 1111-1111");

        result.IsValid.Should().BeTrue();
        result.Brand.Should().Be(CardBrand.Visa);
        result.NormalizedNumber.Should().Be("4111111111111111");
    }

    [Fact]
    public void ValidateShouldRejectWhenLengthDoesNotMatchBrand()
    {
        var result = CreditCardNumberValidator.Validate("3400000000000000");

        result.IsValid.Should().BeFalse();
        result.Failure!.Code.Should().Be("card.invalid_length");
    }
}
