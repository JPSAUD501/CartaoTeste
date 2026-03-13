using System.Net;
using System.Net.Http.Json;
using CreditCardVerifier.Api.Contracts;
using CreditCardVerifier.Domain.Monitoring;
using CreditCardVerifier.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace CreditCardVerifier.IntegrationTests;

public sealed class CardsEndpointTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public CardsEndpointTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostShouldReturnCreatedPersistAndConsumeEvent()
    {
        await _factory.ResetStateAsync();
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/cards",
            new RegisterCardRequest("4111111111111111", "Maria de Souza", new DateOnly(1990, 5, 20)));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var payload = await response.Content.ReadFromJsonAsync<RegisterCardSuccessResponse>();
        payload.Should().NotBeNull();
        payload!.Brand.Should().Be("VISA");
        payload.MaskedCardNumber.Should().Be("411111******1111");

        await EventuallyAsync(() => _factory.IntegrationEventSink.Messages.Count == 1);

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CardRegistrationDbContext>();
        var card = await dbContext.RegisteredCards.FindAsync(payload.Id);
        var monitoringEvents = await dbContext.MonitoringEvents
            .AsNoTracking()
            .OrderBy(monitoringEvent => monitoringEvent.Id)
            .ToListAsync();

        card.Should().NotBeNull();
        card!.CardholderName.Should().Be("Maria de Souza");
        _factory.IntegrationEventSink.Messages.Should().ContainSingle(message => message.CardId == payload.Id);
        monitoringEvents.Select(monitoringEvent => monitoringEvent.Stage).Should().Contain(
            [
                MonitoringStage.RequestReceived,
                MonitoringStage.CardPersisted,
                MonitoringStage.EventPublished,
                MonitoringStage.EventConsumed
            ]);
    }

    [Fact]
    public async Task PostShouldReturnBadRequestWhenPayloadFailsValidation()
    {
        await _factory.ResetStateAsync();
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/cards",
            new RegisterCardRequest("4111A11111111111", "Ana", new DateOnly(2030, 1, 1)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var events = await _factory.GetMonitoringEventsAsync();
        events.Should().ContainSingle(monitoringEvent => monitoringEvent.Stage == MonitoringStage.PayloadRejected);
    }

    [Fact]
    public async Task PostShouldReturnUnprocessableEntityWhenCardFailsBusinessValidation()
    {
        await _factory.ResetStateAsync();
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/cards",
            new RegisterCardRequest("9111111111111111", "Maria de Souza", new DateOnly(1990, 5, 20)));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        _factory.IntegrationEventSink.Messages.Should().BeEmpty();
        var events = await _factory.GetMonitoringEventsAsync();
        events.Select(monitoringEvent => monitoringEvent.Stage).Should().Contain(
            [MonitoringStage.RequestReceived, MonitoringStage.BusinessRejected]);
    }

    [Fact]
    public async Task DashboardEndpointsShouldExposeCurrentMonitoringState()
    {
        await _factory.ResetStateAsync();
        using var client = _factory.CreateClient();

        await client.PostAsJsonAsync(
            "/api/cards",
            new RegisterCardRequest("4012888888881881", "Marina Prado", new DateOnly(1988, 11, 2)));

        await EventuallyAsync(() => _factory.IntegrationEventSink.Messages.Count == 1);

        var summary = await client.GetFromJsonAsync<DashboardSummaryResponse>("/api/dashboard/summary");
        var cards = await client.GetFromJsonAsync<List<DashboardRegisteredCardResponse>>("/api/dashboard/cards?take=5");
        var events = await client.GetFromJsonAsync<List<MonitoringEventResponse>>("/api/dashboard/events?take=10");

        summary.Should().NotBeNull();
        summary!.RegisteredCards.Should().Be(1);
        summary.SuccessfulRegistrations.Should().BeGreaterThanOrEqualTo(1);
        summary.PublishedEvents.Should().BeGreaterThanOrEqualTo(1);
        summary.ConsumedEvents.Should().BeGreaterThanOrEqualTo(1);

        cards.Should().NotBeNullOrEmpty();
        cards![0].MaskedCardNumber.Should().Be("401288******1881");

        events.Should().NotBeNullOrEmpty();
        events!.Select(monitoringEvent => monitoringEvent.Stage).Should().Contain("event-consumed");
    }

    private static async Task EventuallyAsync(Func<bool> predicate)
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            if (predicate())
            {
                return;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException("The expected asynchronous condition was not satisfied in time.");
    }
}
