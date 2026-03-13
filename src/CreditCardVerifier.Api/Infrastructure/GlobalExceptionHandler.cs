using FluentValidation;
using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Domain.Monitoring;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CreditCardVerifier.Api.Infrastructure;

public sealed partial class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    grouping => grouping.Key,
                    grouping => grouping.Select(error => error.ErrorMessage).Distinct().ToArray());

            var problemDetails = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Dados da requisicao invalidos.",
                Detail = "Revise os campos informados e tente novamente."
            };
            var errorSummary = string.Join(
                "; ",
                validationException.Errors.Select(error => $"{error.PropertyName}: {error.ErrorMessage}"));
            var monitoringEventRecorder = httpContext.RequestServices.GetRequiredService<IMonitoringEventRecorder>();
            var timeProvider = httpContext.RequestServices.GetRequiredService<TimeProvider>();
            await monitoringEventRecorder.RecordAsync(
                MonitoringEvent.Create(
                    httpContext.TraceIdentifier,
                    "Api",
                    MonitoringStage.PayloadRejected,
                    MonitoringSeverity.Warning,
                    $"Payload rejeitado pelas validacoes da aplicacao. {errorSummary}",
                    timeProvider.GetUtcNow().UtcDateTime),
                cancellationToken);

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
            return true;
        }

        LogMessages.UnhandledException(_logger, exception);

        var genericProblemDetails = new ProblemDetails
        {
            Title = "Erro interno inesperado.",
            Detail = "Ocorreu uma falha nao tratada durante o processamento da requisicao.",
            Status = StatusCodes.Status500InternalServerError
        };

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(genericProblemDetails, cancellationToken);
        return true;
    }

    private static partial class LogMessages
    {
        [LoggerMessage(
            EventId = 1,
            Level = LogLevel.Error,
            Message = "Unhandled exception while processing the request.")]
        public static partial void UnhandledException(ILogger logger, Exception exception);
    }
}
