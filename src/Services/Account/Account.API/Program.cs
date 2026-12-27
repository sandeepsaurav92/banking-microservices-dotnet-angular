using Account.API.Application;
using Account.API.Data;
using Account.API.Extensions;
using BuildingBlocks.Auth;
using BuildingBlocks.Configuration;
using BuildingBlocks.Logging;
using BuildingBlocks.Middleware;
using BuildingBlocks.Telemetry;
using BuildingBlocks.Web;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyVaultIfConfigured();
builder.AddStructuredLogging();
builder.Services.AddTelemetryIfConfigured(builder.Configuration);
builder.Services.AddDbContext<AccountDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
// Redis distributed cache (Azure Cache for Redis in the cloud).
builder.Services.AddStackExchangeRedisCache(o =>
    o.Configuration = builder.Configuration.GetConnectionString("Redis"));
// CQRS: MediatR handlers + FluentValidation pipeline behaviour.
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<Program>();
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
    cfg.AddOpenBehavior(typeof(AuditBehavior<,>));
});
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddCorsAndRateLimiting(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddSwaggerWithJwt("Banking Account API");
builder.Services.AddHealthChecks();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AccountDbContext>();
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

// Exposed so MediatR/FluentValidation assembly scanning can find this assembly.
public partial class Program { }
