using BuildingBlocks.Auth;
using BuildingBlocks.Configuration;
using BuildingBlocks.Logging;
using BuildingBlocks.Middleware;
using BuildingBlocks.Notifications;
using BuildingBlocks.Telemetry;
using BuildingBlocks.Web;
using Identity.API.Data;
using Identity.API.Extensions;
using Identity.API.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyVaultIfConfigured();          // Azure Key Vault (no-op locally)
builder.AddStructuredLogging();             // Serilog structured logs
builder.Services.AddDbContext<IdentityDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddTelemetryIfConfigured(builder.Configuration);
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<RefreshTokenService>();
builder.Services.AddNotificationClient(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddCorsAndRateLimiting(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddSwaggerWithJwt("Banking Identity API");
builder.Services.AddHealthChecks();

var app = builder.Build();
// Portfolio simplicity: EnsureCreated instead of EF migrations (see README roadmap).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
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
