using CreditCardVerifier.Domain.Cards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditCardVerifier.Infrastructure.Persistence.Configurations;

public sealed class RegisteredCardConfiguration : IEntityTypeConfiguration<RegisteredCard>
{
    public void Configure(EntityTypeBuilder<RegisteredCard> builder)
    {
        builder.ToTable("RegisteredCards");

        builder.HasKey(card => card.Id);

        builder.Property(card => card.Brand)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(card => card.Bin)
            .HasMaxLength(6)
            .IsRequired();

        builder.Property(card => card.Last4)
            .HasMaxLength(4)
            .IsRequired();

        builder.Property(card => card.Length)
            .IsRequired();

        builder.Property(card => card.CardholderName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(card => card.BirthDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(card => card.CreatedAtUtc)
            .HasPrecision(0)
            .IsRequired();

        builder.Ignore(card => card.MaskedCardNumber);

        builder.HasIndex(card => new { card.Bin, card.Last4, card.BirthDate });
    }
}
