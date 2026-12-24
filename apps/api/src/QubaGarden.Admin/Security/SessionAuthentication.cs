using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using QubaGarden.Application.Admin;

namespace QubaGarden.Admin.Security;

/// <summary>Girişi cookie-dəki tokenlə tanıyır; token hər sorğuda bazada yoxlanılır.</summary>
internal sealed class SessionAuthentication(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    AdminAccess access,
    IHostEnvironment environment)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public new const string Scheme = "AdminSession";

    /// <remarks>
    /// <c>__Host-</c>: brauzer cookie-ni yalnız HTTPS və yalnız bu ünvan üçün qəbul edir.
    /// Lokalda HTTPS yoxdur, Chrome bu adı <c>http://localhost</c>-da rədd edir.
    /// </remarks>
    public static string CookieName(IHostEnvironment environment) =>
        environment.IsDevelopment() ? "qubagarden-admin" : "__Host-qubagarden-admin";

    public static CookieOptions CookieOptions => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true,
    };

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Cookies[CookieName(environment)] is not { Length: > 0 } token)
        {
            return AuthenticateResult.NoResult();
        }

        if (!await access.IsActiveAsync(token, Context.RequestAborted).ConfigureAwait(false))
        {
            return AuthenticateResult.Fail("Giriş bitib.");
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, AdminAccess.Actor)], Scheme);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme));
    }
}
