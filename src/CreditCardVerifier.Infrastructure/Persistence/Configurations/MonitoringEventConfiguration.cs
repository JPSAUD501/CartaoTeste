using CreditCardVerifier.Domain.Monitoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CreditCardVerifier.Infrastructure.Persistence.Configurations;

public sealed class MonitoringEventConfiguration : IEntityTypeConfiguration<MonitoringEvent>
{
    public void Configure(EntityTypeBuilder<MonitoringEvent> builder)
    {
        builder.ToTable("MonitoringEvents");

        builder.HasKey(monitoringEvent => monitoringEvent.Id);

        builder.Property(monitoringEvent => monitoringEvent.Id)
            .ValueGeneratedOnAdd();

        builder.Property(monitoringEvent => monitoringEvent.TraceId)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(monitoringEvent => monitoringEvent.Source)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(monitoringEvent => monitoringEvent.Stage)
            .HasConversion<string>()
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(monitoringEvent => monitoringEvent.Severity)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(monitoringEvent => monitoringEvent.Brand)
            .HasMaxLength(32);

        builder.Property(monitoringEvent => monitoringEvent.MaskedCardNumber)
            .HasMaxLength(32);

        builder.Property(monitoringEvent => monitoringEvent.Message)
            .HasMaxLength(400)
            .IsRequired();

        builder.Property(monitoringEvent => monitoringEvent.OccurredAtUtc)
            .HasPrecision(0)
            .IsRequired();

        builder.HasIndex(monitoringEvent => monitoringEvent.TraceId);
        builder.HasIndex(monitoringEvent => monitoringEvent.Stage);
        builder.HasIndex(monitoringEvent => monitoringEvent.OccurredAtUtc);
    }
}
