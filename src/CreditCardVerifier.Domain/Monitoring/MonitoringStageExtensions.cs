namespace CreditCardVerifier.Domain.Monitoring;

public static class MonitoringStageExtensions
{
    public static string ToToken(this MonitoringStage stage) =>
        stage switch
        {
            MonitoringStage.RequestReceived => "request-received",
            MonitoringStage.PayloadRejected => "payload-rejected",
            MonitoringStage.BusinessRejected => "business-rejected",
            MonitoringStage.CardPersisted => "card-persisted",
            MonitoringStage.EventPublished => "event-published",
            MonitoringStage.EventConsumed => "event-consumed",
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "Unsupported monitoring stage.")
        };
}
