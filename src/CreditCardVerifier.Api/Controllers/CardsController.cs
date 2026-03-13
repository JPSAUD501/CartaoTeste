using CreditCardVerifier.Api.Contracts;
using CreditCardVerifier.Application.Features.Cards.RegisterCard;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CreditCardVerifier.Api.Controllers;

[ApiController]
[Route("api/cards")]
public sealed class CardsController : ControllerBase
{
    private readonly ISender _sender;

    public CardsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost]
    [ProducesResponseType(typeof(RegisterCardSuccessResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterCardRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new RegisterCardCommand(request.CardNumber, request.CardholderName, request.BirthDate),
            cancellationToken);

        if (!result.IsSuccess)
        {
            var problemDetails = new ProblemDetails
            {
                Title = "Cartao invalido.",
                Detail = result.Error!.Message,
                Status = StatusCodes.Status422UnprocessableEntity
            };

            problemDetails.Extensions["code"] = result.Error.Code;

            return UnprocessableEntity(problemDetails);
        }

        var response = new RegisterCardSuccessResponse(
            result.Value!.Id,
            result.Value.Brand,
            result.Value.MaskedCardNumber,
            result.Value.CreatedAtUtc);

        return Created($"/api/cards/{response.Id}", response);
    }
}
