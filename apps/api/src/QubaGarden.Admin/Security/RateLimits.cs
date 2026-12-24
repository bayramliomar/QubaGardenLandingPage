using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace QubaGarden.Admin.Security;

internal static class RateLimits
{
    /// <summary>Giriş və quraşdırma: ünvan başına 5 cəhd / 15 dəqiqə (SECURITY.md §4).</summary>
    public const string SignIn = "sign-in";

    /// <summary>Təqvim: saatda 30 dəyişiklik. Oğurlanmış girişin zərərini məhdudlaşdırır.</summary>
    public const string Calendar = "calendar";

    /// <summary>Məzmun və yükləmə: saatda 200.</summary>
    public const string Content = "content";

    public static void AddAdminRateLimits(this IServiceCollection services) => services.AddRateLimiter(limiter =>
    {
        limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        limiter.OnRejected = async (context, cancellationToken) =>
        {
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            {
                context.HttpContext.Response.Headers.RetryAfter =
                    ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            }

            await Results.Problem("Çox cəhd edildi. Bir az sonra yenidən yoxlayın.", statusCode: StatusCodes.Status429TooManyRequests)
                .ExecuteAsync(context.HttpContext)
                .ConfigureAwait(false);
        };

        limiter.AddPolicy(SignIn, context => Window(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown", 5, TimeSpan.FromMinutes(15)));
        limiter.AddPolicy(Calendar, _ => Window(Calendar, 30, TimeSpan.FromHours(1)));
        limiter.AddPolicy(Content, _ => Window(Content, 200, TimeSpan.FromHours(1)));
    });

    private static RateLimitPartition<string> Window(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
        });
}
