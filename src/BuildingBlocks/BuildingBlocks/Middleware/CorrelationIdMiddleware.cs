namespace BuildingBlocks.Middleware;

/// <summary>
/// Correlation ID: every request gets an X-Correlation-ID (client-supplied or
/// generated). It is echoed in the response and pushed into the log context, so
/// one user action can be traced across gateway -> services in the logs.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var incoming)
            && !string.IsNullOrWhiteSpace(incoming)
            ? incoming.ToString()
            : Guid.NewGuid().ToString("N");
        context.Items[HeaderName] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
            await next(context);
    }
}
