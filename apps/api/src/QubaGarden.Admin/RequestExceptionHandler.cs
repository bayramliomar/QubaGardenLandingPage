using Microsoft.AspNetCore.Diagnostics;
using QubaGarden.Domain.Common;

namespace QubaGarden.Admin;

/// <summary>Səhv sorğu 400 alır, qayda pozuntusu izah olunur; qalan xətaların detalı yalnız log-dadır.</summary>
internal sealed class RequestExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, message) = exception switch
        {
            DomainException => (StatusCodes.Status400BadRequest, exception.Message),
            BadHttpRequestException bad => (bad.StatusCode, "Sorğu düzgün deyil."),
            _ => (0, string.Empty),
        };

        if (status == 0)
        {
            return false;
        }

        await Results.Problem(message, statusCode: status)
            .ExecuteAsync(httpContext)
            .ConfigureAwait(false);
        return true;
    }
}
