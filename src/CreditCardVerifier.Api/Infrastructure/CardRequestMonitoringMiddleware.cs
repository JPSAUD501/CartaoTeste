using CreditCardVerifier.Application.Abstractions.Persistence;
using CreditCardVerifier.Domain.Monitoring;

namespace CreditCardVerifier.Api.Infrastructure;

public sealed class CardRequestMonitoringMiddleware : IMiddleware
{
    private readonly IMonitoringEventRecorder _monitoringEventRecorder;
    private readonly TimeProvider _timeProvider;

    public CardRequestMonitoringMiddleware(
        IMonitoringEventRecorder monitoringEventRecorder,
        TimeProvider timeProvider)
    {
        _monitoringEventRecorder = monitoringEventRecorder;
        _timeProvider = timeProvider;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Trace-Id"] = context.TraceIdentifier;
            return Task.CompletedTask;
        });

        if (HttpMethods.IsPost(context.Request.Method) &&
            context.Request.Path.Equals("/api/cards", StringComparison.OrdinalIgnoreCase))
        {
            await _monitoringEventRecorder.RecordAsync(
                MonitoringEvent.Create(
                    context.TraceIdentifier,
                    "Api",
                    MonitoringStage.RequestReceived,
                    MonitoringSeverity.Info,
                    "Nova solicitacao de validacao recebida pela API.",
                    _timeProvider.GetUtcNow().UtcDateTime),
                context.RequestAborted);
        }

        await next(context);
    }
}
