using CreditCardVerifier.Domain.Cards;
using CreditCardVerifier.Infrastructure.Persistence.Configurations;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace CreditCardVerifier.Infrastructure.Persistence;

public sealed class CardRegistrationDbContext : DbContext
{
    public CardRegistrationDbContext(DbContextOptions<CardRegistrationDbContext> options)
        : base(options)
    {
    }

    public DbSet<RegisteredCard> RegisteredCards => Set<RegisteredCard>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new RegisteredCardConfiguration());
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
