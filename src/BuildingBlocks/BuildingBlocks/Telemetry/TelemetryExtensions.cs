namespace BuildingBlocks.Telemetry;

/// <summary>
/// Azure Application Insights telemetry. Enabled only when
/// APPLICATIONINSIGHTS_CONNECTION_STRING is set (from Key Vault / environment
/// in Azure); locally it is unset and the app runs fine without telemetry.
/// Logs are structured (Serilog) and correlation-id enriched, which keeps the
/// codebase OpenTelemetry-ready: swapping in the OpenTelemetry exporter later
/// needs no changes in service code.
/// </summary>
public static class TelemetryExtensions
{
    public static IServiceCollection AddTelemetryIfConfigured(
        this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config["APPLICATIONINSIGHTS_CONNECTION_STRING"];
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddApplicationInsightsTelemetry(options =>
                options.ConnectionString = connectionString);
        }
        return services;
    }
}
