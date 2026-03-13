namespace CreditCardVerifier.Domain.Monitoring;

public sealed class MonitoringEvent
{
    private MonitoringEvent()
    {
    }

    private MonitoringEvent(
        string traceId,
        string source,
        MonitoringStage stage,
        MonitoringSeverity severity,
        Guid? cardId,
        string? brand,
        string? maskedCardNumber,
        string message,
        DateTime occurredAtUtc)
    {
        TraceId = traceId;
        Source = source;
        Stage = stage;
        Severity = severity;
        CardId = cardId;
        Brand = brand;
        MaskedCardNumber = maskedCardNumber;
        Message = message;
        OccurredAtUtc = occurredAtUtc;
    }

    public long Id { get; private set; }

    public string TraceId { get; private set; } = string.Empty;

    public string Source { get; private set; } = string.Empty;

    public MonitoringStage Stage { get; private set; }

    public MonitoringSeverity Severity { get; private set; }

    public Guid? CardId { get; private set; }

    public string? Brand { get; private set; }

    public string? MaskedCardNumber { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public DateTime OccurredAtUtc { get; private set; }

    public static MonitoringEvent Create(
        string traceId,
        string source,
        MonitoringStage stage,
        MonitoringSeverity severity,
        string message,
        DateTime occurredAtUtc,
        Guid? cardId = null,
        string? brand = null,
        string? maskedCardNumber = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(traceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        return new MonitoringEvent(
            traceId.Trim(),
            source.Trim(),
            stage,
            severity,
            cardId,
            string.IsNullOrWhiteSpace(brand) ? null : brand.Trim(),
            string.IsNullOrWhiteSpace(maskedCardNumber) ? null : maskedCardNumber.Trim(),
            message.Trim(),
            occurredAtUtc);
    }
}
