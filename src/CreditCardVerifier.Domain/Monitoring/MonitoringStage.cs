namespace CreditCardVerifier.Domain.Monitoring;

public enum MonitoringStage
{
    RequestReceived = 1,
    PayloadRejected = 2,
    BusinessRejected = 3,
    CardPersisted = 4,
    EventPublished = 5,
    EventConsumed = 6
}
