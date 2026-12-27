using Serilog;

namespace BuildingBlocks.Logging;

/// <summary>Structured logging (Serilog) to console; in Azure this flows to Log Analytics.</summary>
public static class SerilogExtensions
{
    public static WebApplicationBuilder AddStructuredLogging(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((ctx, cfg) => cfg
            .ReadFrom.Configuration(ctx.Configuration)
            .Enrich.FromLogContext()
            .WriteTo.Console());
        return builder;
    }
}
