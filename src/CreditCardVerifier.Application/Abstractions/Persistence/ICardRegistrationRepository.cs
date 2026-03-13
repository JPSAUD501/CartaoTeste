using CreditCardVerifier.Domain.Cards;

namespace CreditCardVerifier.Application.Abstractions.Persistence;

public interface ICardRegistrationRepository
{
    Task AddAsync(RegisteredCard registeredCard, CancellationToken cancellationToken);

    Task<RegisteredCard?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
