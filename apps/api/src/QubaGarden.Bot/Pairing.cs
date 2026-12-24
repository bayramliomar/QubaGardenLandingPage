using System.Globalization;
using System.Security.Cryptography;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Bot;

/// <summary>
/// Botu sahibkarın hesabına bağlayır. Botu tapan hər kəs ona yaza bilər, ona görə hesab
/// yalnız serverin göstərdiyi birdəfəlik kodla tanınır.
/// </summary>
public sealed class Pairing(IBotMessenger messenger, TimeProvider timeProvider)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    /// <summary><paramref name="screen"/> — insana göstərilən, <paramref name="result"/> — yalnız hesabın nömrəsi.</summary>
    public async Task<int> RunAsync(TextWriter screen, TextWriter result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(result);

        try
        {
            var code = RandomNumberGenerator.GetHexString(32, lowercase: true);
            var username = await messenger.GetUsernameAsync(cancellationToken).ConfigureAwait(false);

            // Windows terminalında pozulmasın deyə yalnız ASCII hərflər.
            await screen.WriteLineAsync($"\nBu linki acin ve Telegram-da START basin (5 deqiqe vaxt var):\n\n  https://t.me/{username}?start={code}\n")
                .ConfigureAwait(false);

            var deadline = timeProvider.GetUtcNow() + Timeout;
            long offset = 0;

            while (timeProvider.GetUtcNow() < deadline)
            {
                foreach (var message in await messenger.ReceiveAsync(offset, Wait, cancellationToken).ConfigureAwait(false))
                {
                    offset = message.UpdateId + 1;

                    if (!message.IsPrivate || message.Text != $"/start {code}")
                    {
                        continue;
                    }

                    // Oxundu kimi təsdiqlənir ki, işə düşən bot onu yenidən almasın.
                    await messenger.ReceiveAsync(offset, TimeSpan.Zero, cancellationToken).ConfigureAwait(false);
                    await messenger
                        .SendAsync(message.SenderId, "✅ Bot qoşuldu. Panelin linki üçün /link yazın.", cancellationToken)
                        .ConfigureAwait(false);
                    await result.WriteLineAsync(message.SenderId.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
                    return 0;
                }
            }

            await screen.WriteLineAsync("Vaxt bitdi, bot qosulmadi.").ConfigureAwait(false);
        }
        catch (BotMessengerException error)
        {
            await screen.WriteLineAsync($"Alinmadi: {error.Message}. Acari yoxlayin.").ConfigureAwait(false);
        }

        return 1;
    }
}
