using BuildingBlocks.Auth;
using BuildingBlocks.Configuration;
using BuildingBlocks.Logging;
using BuildingBlocks.Middleware;
using BuildingBlocks.Telemetry;
using Notification.API.Extensions;
using Notification.API.Services;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyVaultIfConfigured();   // SMTP + Twilio secrets from Key Vault in Azure
builder.AddStructuredLogging();
builder.Services.AddTelemetryIfConfigured(builder.Configuration);
builder.Services.AddHttpClient();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<ISmsSender, TwilioSmsSender>();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddSwaggerWithJwt("Banking Notification API");
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();
