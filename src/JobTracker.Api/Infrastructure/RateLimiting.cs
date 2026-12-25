using System.Threading.RateLimiting;

namespace JobTracker.Api.Infrastructure;

public static class RateLimiting
{
    public const string AuthPolicy = "auth";

    /// <summary>Slows down password guessing by limiting auth requests per IP address.</summary>
    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AuthPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = context.RequestServices.GetRequiredService<IConfiguration>()
                        .GetValue("RateLimiting:AuthRequestsPerMinute", 10),
                    Window = TimeSpan.FromMinutes(1)
                }));
        });
}
