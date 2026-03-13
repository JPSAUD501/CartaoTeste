using System.Net;
using System.Net.Http.Json;
using CreditCardVerifier.Api.Contracts;
using CreditCardVerifier.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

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

        card.Should().NotBeNull();
        card!.CardholderName.Should().Be("Maria de Souza");
        _factory.IntegrationEventSink.Messages.Should().ContainSingle(message => message.CardId == payload.Id);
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
