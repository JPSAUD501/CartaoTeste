using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Domain.Cards;
using Microsoft.EntityFrameworkCore;

namespace CreditCardVerifier.Infrastructure.Persistence;

public sealed class CardRegistrationRepository : ICardRegistrationRepository
{
    private readonly CardRegistrationDbContext _dbContext;

    public CardRegistrationRepository(CardRegistrationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(RegisteredCard registeredCard, CancellationToken cancellationToken)
    {
        await _dbContext.RegisteredCards.AddAsync(registeredCard, cancellationToken);
    }

    public Task<RegisteredCard?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _dbContext.RegisteredCards.SingleOrDefaultAsync(card => card.Id == id, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
