namespace CreditCardVerifier.Api.Contracts;

public sealed record DashboardSummaryResponse(
    int RegisteredCards,
    int SuccessfulRegistrations,
    int RejectedRequests,
    int PublishedEvents,
    int ConsumedEvents,
    DateTime LastUpdatedAtUtc);
