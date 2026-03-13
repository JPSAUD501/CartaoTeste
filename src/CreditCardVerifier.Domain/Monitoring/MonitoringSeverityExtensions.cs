namespace CreditCardVerifier.Domain.Monitoring;

public static class MonitoringSeverityExtensions
{
    public static string ToToken(this MonitoringSeverity severity) =>
        severity switch
        {
            MonitoringSeverity.Info => "info",
            MonitoringSeverity.Warning => "warning",
            MonitoringSeverity.Error => "error",
            _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, "Unsupported monitoring severity.")
        };
}
