using CreditCardVerifier.Domain.Cards;
using FluentValidation;

namespace CreditCardVerifier.Application.Features.Cards.RegisterCard;

public sealed class RegisterCardCommandValidator : AbstractValidator<RegisterCardCommand>
{
    public RegisterCardCommandValidator(TimeProvider timeProvider)
    {
        RuleFor(command => command.CardNumber)
            .NotEmpty()
            .WithMessage("O numero do cartao e obrigatorio.")
            .Must(ContainOnlySupportedCharacters)
            .WithMessage("O numero do cartao deve conter apenas digitos, espacos ou hifens.");

        RuleFor(command => command.CardholderName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("O nome completo e obrigatorio.")
            .MinimumLength(5)
            .WithMessage("Informe o nome completo do titular.")
            .MaximumLength(200)
            .WithMessage("O nome completo deve ter no maximo 200 caracteres.");

        RuleFor(command => command.BirthDate)
            .Must(date => date < DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
            .WithMessage("A data de nascimento deve estar no passado.")
            .Must(date => date > new DateOnly(1900, 1, 1))
            .WithMessage("A data de nascimento informada e invalida.");
    }

    private static bool ContainOnlySupportedCharacters(string cardNumber)
    {
        var normalizedNumber = CreditCardNumberValidator.Normalize(cardNumber);
        return normalizedNumber.All(char.IsDigit);
    }
}
