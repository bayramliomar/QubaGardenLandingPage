using FluentValidation;
using QubaGarden.Admin.Security;
using QubaGarden.Application.Admin;

namespace QubaGarden.Admin.Endpoints;

internal sealed record SignInRequest(string Password, string Code);

internal sealed record SetupTokenRequest(string Token);

internal sealed record SetupRequest(string Token, string Password, string Code);

internal static class AccessEndpoints
{
    private const int MinPasswordLength = 12;

    /// <summary>Çox uzun şifrə hash-ləməni yavaşlatmaq üçün işlədilə bilər.</summary>
    private const int MaxLength = 200;

    public static void MapAccess(this RouteGroupBuilder api)
    {
        var open = api.MapGroup(string.Empty).AllowAnonymous().RequireRateLimiting(RateLimits.SignIn);
        open.MapPost("/session", SignInAsync).Validate(new SignInValidator());
        open.MapPost("/setup", BeginSetupAsync).Validate(new SetupTokenValidator());
        open.MapPost("/setup/complete", CompleteSetupAsync).Validate(new SetupValidator());

        api.MapGet("/session", () => Results.NoContent());
        api.MapDelete("/session", (AdminAccess access, IHostEnvironment environment, HttpContext http, CancellationToken token) =>
            SignOutAsync(access, environment, http, everywhere: false, token));
        api.MapDelete("/sessions", (AdminAccess access, IHostEnvironment environment, HttpContext http, CancellationToken token) =>
            SignOutAsync(access, environment, http, everywhere: true, token));
    }

    private static async Task<IResult> SignInAsync(
        SignInRequest request, AdminAccess access, IHostEnvironment environment, HttpContext http, CancellationToken cancellationToken)
    {
        var client = BlockedAddresses.ClientOf(http);
        var result = await access.SignInAsync(request.Password, request.Code, client, cancellationToken).ConfigureAwait(false);

        switch (result)
        {
            case { Status: SignInStatus.Success, Token: { } token }:
                http.Response.Cookies.Append(SessionAuthentication.CookieName(environment), token, SessionAuthentication.CookieOptions);
                return Results.NoContent();
            case { Status: SignInStatus.Locked }:
                return Results.Problem(
                    "5 səhv cəhd oldu. 15 dəqiqə sonra yenidən yoxlayın.", statusCode: StatusCodes.Status429TooManyRequests);
            case { Status: SignInStatus.Blocked }:
                return Results.Problem(
                    $"{AddressGuard.MaxFailures} səhv cəhd oldu. Panel bu internet ünvanına bağlandı.",
                    statusCode: StatusCodes.Status403Forbidden);
            case { AttemptsLeft: { } left }:
                return Results.Problem(
                    $"Şifrə və ya kod səhvdir. {left} cəhd qaldı, sonra panel bu internet ünvanına həmişəlik bağlanacaq.",
                    statusCode: StatusCodes.Status401Unauthorized);
            default:
                return Results.Problem("Şifrə və ya kod səhvdir.", statusCode: StatusCodes.Status401Unauthorized);
        }
    }

    private static async Task<IResult> BeginSetupAsync(
        SetupTokenRequest request, AdminSetup setup, CancellationToken cancellationToken) =>
        await setup.GetTotpSecretAsync(request.Token, cancellationToken).ConfigureAwait(false) is { } secret
            ? Results.Ok(new { secret })
            : Results.Problem("Link köhnəlib və ya artıq istifadə olunub.", statusCode: StatusCodes.Status404NotFound);

    private static async Task<IResult> CompleteSetupAsync(
        SetupRequest request, AdminSetup setup, CancellationToken cancellationToken) =>
        await setup.CompleteAsync(request.Token, request.Password, request.Code, cancellationToken)
            .ConfigureAwait(false) is { } recoveryCodes
            ? Results.Ok(new { recoveryCodes })
            : Results.Problem(
                "Kod səhvdir və ya linkin vaxtı bitib.", statusCode: StatusCodes.Status400BadRequest);

    private static async Task<IResult> SignOutAsync(
        AdminAccess access, IHostEnvironment environment, HttpContext http, bool everywhere, CancellationToken cancellationToken)
    {
        if (http.Request.Cookies[SessionAuthentication.CookieName(environment)] is { } token)
        {
            await access.SignOutAsync(token, everywhere, cancellationToken).ConfigureAwait(false);
        }

        http.Response.Cookies.Delete(SessionAuthentication.CookieName(environment), SessionAuthentication.CookieOptions);
        return Results.NoContent();
    }

    private sealed class SignInValidator : AbstractValidator<SignInRequest>
    {
        public SignInValidator()
        {
            RuleFor(r => r.Password).NotEmpty().MaximumLength(MaxLength).WithMessage("Şifrəni yazın.");
            RuleFor(r => r.Code).NotEmpty().MaximumLength(MaxLength).WithMessage("Kodu yazın.");
        }
    }

    private sealed class SetupTokenValidator : AbstractValidator<SetupTokenRequest>
    {
        public SetupTokenValidator() =>
            RuleFor(r => r.Token).NotEmpty().MaximumLength(MaxLength).WithMessage("Link natamamdır.");
    }

    private sealed class SetupValidator : AbstractValidator<SetupRequest>
    {
        public SetupValidator()
        {
            RuleFor(r => r.Token).NotEmpty().MaximumLength(MaxLength).WithMessage("Link natamamdır.");
            RuleFor(r => r.Password)
                .NotNull()
                .Length(MinPasswordLength, MaxLength)
                .WithMessage($"Şifrə ən azı {MinPasswordLength} simvol olmalıdır.")
                .Must(password => password?.Distinct().Count() >= 5)
                .WithMessage("Şifrə çox sadədir.");
            RuleFor(r => r.Code).NotEmpty().MaximumLength(MaxLength).WithMessage("Kodu yazın.");
        }
    }
}
