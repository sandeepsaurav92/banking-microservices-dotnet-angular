using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace BuildingBlocks.Web;

/// <summary>Shared web concerns: CORS for the Angular app + basic rate limiting.</summary>
public static class WebExtensions
{
    public const string CorsPolicy = "AngularApp";
    public const string RateLimitPolicy = "fixed";

    public static IServiceCollection AddCorsAndRateLimiting(
        this IServiceCollection services, IConfiguration config)
    {
        var origins = config.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:4200"];
        services.AddCors(o => o.AddPolicy(CorsPolicy, p => p
            .WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));
        // Fixed-window limiter: protects auth and money endpoints from abuse.
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddFixedWindowLimiter(RateLimitPolicy, opt =>
            {
                opt.PermitLimit = 100;
                opt.Window = TimeSpan.FromMinutes(1);
                opt.QueueLimit = 0;
            });
        });
        return services;
    }
}
