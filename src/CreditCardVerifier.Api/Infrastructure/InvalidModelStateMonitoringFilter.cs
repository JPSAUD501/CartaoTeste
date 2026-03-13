using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Domain.Monitoring;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CreditCardVerifier.Api.Infrastructure;

public sealed class InvalidModelStateMonitoringFilter : IAsyncActionFilter, IOrderedFilter
{
    public int Order => int.MinValue;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ModelState.IsValid)
        {
            await next();
            return;
        }

        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(
                entry =>
                {
                    var messages = entry.Value!.Errors.Select(error => error.ErrorMessage).Distinct();
                    return $"{entry.Key}: {string.Join(" | ", messages)}";
                });

        var monitoringEventRecorder = context.HttpContext.RequestServices.GetRequiredService<IMonitoringEventRecorder>();
        var timeProvider = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();

        await monitoringEventRecorder.RecordAsync(
            MonitoringEvent.Create(
                context.HttpContext.TraceIdentifier,
                "Api",
                MonitoringStage.PayloadRejected,
                MonitoringSeverity.Warning,
                $"Payload rejeitado durante o model binding. {string.Join("; ", errors)}",
                timeProvider.GetUtcNow().UtcDateTime),
            context.HttpContext.RequestAborted);

        var problemDetails = new ValidationProblemDetails(context.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Dados da requisicao invalidos.",
            Detail = "Revise os campos informados e tente novamente."
        };

        context.Result = new BadRequestObjectResult(problemDetails);
    }
}
