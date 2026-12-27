namespace BuildingBlocks.Notifications;

public static class NotificationClientExtensions
{
    /// <summary>Registers the typed NotificationClient (base URL + internal key from config).</summary>
    public static IServiceCollection AddNotificationClient(
        this IServiceCollection services, IConfiguration config)
    {
        services.AddHttpClient<NotificationClient>(client =>
        {
            client.BaseAddress = new Uri(
                config["Services:NotificationApi"] ?? "http://localhost:5004");
            client.DefaultRequestHeaders.Add("X-Internal-Key",
                config["InternalApi:Key"] ?? string.Empty);
            client.Timeout = TimeSpan.FromSeconds(5);
        });
        return services;
    }
}
