using QubaGarden.Application.Visits;

namespace QubaGarden.Admin.Security;

/// <summary>Panelə daxil olmuş adamın ünvanı sahibkarındır: onun sayta girişləri statistikada sayılmır.</summary>
internal sealed class OwnerVisitFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;

        if (http.User.Identity is { IsAuthenticated: true } && http.Connection.RemoteIpAddress is { } address)
        {
            var plain = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
            await http.RequestServices.GetRequiredService<ExcludeOwner>()
                .ExecuteAsync(plain.ToString(), http.RequestAborted).ConfigureAwait(false);
        }

        return await next(context).ConfigureAwait(false);
    }
}
