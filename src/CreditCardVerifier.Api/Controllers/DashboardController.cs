using CreditCardVerifier.Api.Contracts;
using CreditCardVerifier.Api.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace CreditCardVerifier.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly DashboardDataService _dashboardDataService;

    public DashboardController(DashboardDataService dashboardDataService)
    {
        _dashboardDataService = dashboardDataService;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryResponse), StatusCodes.Status200OK)]
    public Task<DashboardSummaryResponse> GetSummary(CancellationToken cancellationToken) =>
        _dashboardDataService.GetSummaryAsync(cancellationToken);

    [HttpGet("cards")]
    [ProducesResponseType(typeof(IReadOnlyCollection<DashboardRegisteredCardResponse>), StatusCodes.Status200OK)]
    public async Task<IReadOnlyCollection<DashboardRegisteredCardResponse>> GetCards(
        [FromQuery] int take = 8,
        CancellationToken cancellationToken = default) =>
        await _dashboardDataService.GetLatestCardsAsync(Math.Clamp(take, 1, 24), cancellationToken);

    [HttpGet("events")]
    [ProducesResponseType(typeof(IReadOnlyCollection<MonitoringEventResponse>), StatusCodes.Status200OK)]
    public async Task<IReadOnlyCollection<MonitoringEventResponse>> GetEvents(
        [FromQuery] int take = 24,
        CancellationToken cancellationToken = default) =>
        await _dashboardDataService.GetLatestEventsAsync(Math.Clamp(take, 1, 120), cancellationToken);
}
