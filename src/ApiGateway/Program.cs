using BuildingBlocks.Auth;
using BuildingBlocks.Configuration;
using BuildingBlocks.Logging;
using BuildingBlocks.Middleware;
using BuildingBlocks.Telemetry;
using BuildingBlocks.Web;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyVaultIfConfigured();
builder.AddStructuredLogging();
builder.Services.AddTelemetryIfConfigured(builder.Configuration);
// JWT is validated at the gateway first (defence in depth: services validate too).
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization(options =>
    options.AddPolicy("authenticated", policy => policy.RequireAuthenticatedUser()));
builder.Services.AddCorsAndRateLimiting(builder.Configuration);
// YARP reverse proxy. Downstream health checks + passive failure detection
// give basic resilience at the edge; per-service Polly policies handle retries.
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseCors(WebExtensions.CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapReverseProxy().RequireRateLimiting(WebExtensions.RateLimitPolicy);
app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Ok(new
{
    service = "Banking API Gateway",
    routes = new[] { "/api/auth/*", "/api/accounts/*", "/api/transactions/*" }
}));
app.Run();
