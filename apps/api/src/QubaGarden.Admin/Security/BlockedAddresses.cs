using QubaGarden.Application.Admin;

namespace QubaGarden.Admin.Security;

/// <summary>Bloklanmış ünvan üçün panel yoxdur: düzgün linklə də, açıq girişlə də.</summary>
internal static class BlockedAddresses
{
    public static string ClientOf(HttpContext context) =>
        AddressGuard.Describe(context.Connection.RemoteIpAddress?.ToString() ?? "unknown");

    public static void UseBlockedAddresses(this WebApplication app) => app.Use(async (context, next) =>
    {
        var guard = context.RequestServices.GetRequiredService<AddressGuard>();

        if (await guard.IsBlockedAsync(ClientOf(context), context.RequestAborted).ConfigureAwait(false))
        {
            await EntryKey.WriteNotFoundAsync(context).ConfigureAwait(false);
            return;
        }

        await next(context).ConfigureAwait(false);
    });
}
