using CreditCardVerifier.Application.Features.Cards.RegisterCard;
using FluentAssertions;

namespace CreditCardVerifier.Application.Tests;

public sealed class RegisterCardCommandValidatorTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 3, 13, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ValidateShouldFailWhenBirthDateIsInTheFuture()
    {
        var validator = new RegisterCardCommandValidator(new FakeTimeProvider(FixedNow));
        var command = new RegisterCardCommand("4111111111111111", "Maria de Souza", new DateOnly(2026, 3, 14), "trace-validator-1");

        var result = await validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(RegisterCardCommand.BirthDate));
    }

    [Fact]
    public async Task ValidateShouldFailWhenCardNumberContainsUnsupportedCharacters()
    {
        var validator = new RegisterCardCommandValidator(new FakeTimeProvider(FixedNow));
        var command = new RegisterCardCommand("4111a11111111111", "Maria de Souza", new DateOnly(1990, 5, 20), "trace-validator-2");

        var result = await validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(RegisterCardCommand.CardNumber));
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FakeTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
