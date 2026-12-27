using BuildingBlocks.Auth;
using BuildingBlocks.Configuration;
using BuildingBlocks.Logging;
using BuildingBlocks.Middleware;
using BuildingBlocks.Notifications;
using BuildingBlocks.Telemetry;
using BuildingBlocks.Web;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using Transaction.API.Application;
using Transaction.API.Data;
using Transaction.API.Extensions;
using Transaction.API.Services;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyVaultIfConfigured();
builder.AddStructuredLogging();
builder.Services.AddTelemetryIfConfigured(builder.Configuration);
builder.Services.AddDbContext<TransactionDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddHttpContextAccessor();

// Inter-service HTTP with Polly resilience:
//  - Retry: 3 attempts, exponential backoff with jitter (transient faults only)
//  - Circuit breaker: stop hammering a failing Account service for 30s
//  - Timeout: fail fast instead of hanging a request thread
builder.Services.AddHttpClient<AccountApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:AccountApi"]
        ?? "http://localhost:5002");
    client.DefaultRequestHeaders.Add("X-Internal-Key",
        builder.Configuration["InternalApi:Key"] ?? string.Empty);
})
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .WaitAndRetryAsync(3, attempt =>
        TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt))
        + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 100))))
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(handledEventsAllowedBeforeBreaking: 5,
        durationOfBreak: TimeSpan.FromSeconds(30)))
.AddPolicyHandler(Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(10)));

builder.Services.AddNotificationClient(builder.Configuration);
builder.Services.AddScoped<OtpService>();
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<Program>();
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
    cfg.AddOpenBehavior(typeof(AuditBehavior<,>));
});
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddCorsAndRateLimiting(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddSwaggerWithJwt("Banking Transaction API");
builder.Services.AddHealthChecks();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TransactionDbContext>();
    db.Database.EnsureCreated();
}
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors(WebExtensions.CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers().RequireRateLimiting(WebExtensions.RateLimitPolicy);
app.MapHealthChecks("/health");
app.Run();

public partial class Program { }
