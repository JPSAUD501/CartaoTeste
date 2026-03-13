namespace CreditCardVerifier.Domain.Cards;

public static class LuhnValidator
{
    public static bool IsValid(string cardNumber)
    {
        var sum = 0;
        var shouldDouble = false;

        for (var index = cardNumber.Length - 1; index >= 0; index--)
        {
            var digit = cardNumber[index] - '0';

            if (shouldDouble)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
            shouldDouble = !shouldDouble;
        }

        return sum % 10 == 0;
    }
}
