namespace QubaGarden.Admin.Security;

internal static class SecurityHeaders
{
    /// <summary>Saytın mövcud şəkil və videoları buradadır.</summary>
    private const string MediaHost = "https://pub-86580cd82f124d3082f47fd3d2a40d59.r2.dev";

    private const string ContentSecurityPolicy =
        "default-src 'self'; "
        + $"img-src 'self' blob: data: {MediaHost}; "
        + $"media-src 'self' blob: {MediaHost}; "
        + "object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";

    public static void UseSecurityHeaders(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            headers["X-Robots-Tag"] = "noindex, nofollow";

            if (context.Request.Path.StartsWithSegments("/api", StringComparison.Ordinal))
            {
                headers.CacheControl = "no-store";
            }

            await next(context).ConfigureAwait(false);
        });
    }
}

/// <summary>
/// Dəyişiklik sorğusu xüsusi başlıq tələb edir. Başqa sayt onu icazəsiz göndərə bilmir (CSRF).
/// </summary>
internal sealed class SameSiteFilter : IEndpointFilter
{
    public const string HeaderName = "X-Admin-Request";

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.HttpContext.Request;

        return HttpMethods.IsGet(request.Method) || request.Headers.ContainsKey(HeaderName)
            ? next(context)
            : ValueTask.FromResult<object?>(Results.Problem("Sorğu paneldən gəlməyib.", statusCode: StatusCodes.Status403Forbidden));
    }
}
