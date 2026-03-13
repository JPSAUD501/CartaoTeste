namespace CreditCardVerifier.Api.Contracts;

public sealed record MonitoringEventResponse(
    long Id,
    string TraceId,
    string Source,
    string Stage,
    string Severity,
    Guid? CardId,
    string? Brand,
    string? MaskedCardNumber,
    string Message,
    DateTime OccurredAtUtc);
