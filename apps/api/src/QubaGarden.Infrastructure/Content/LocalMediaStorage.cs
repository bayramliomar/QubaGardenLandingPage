using Microsoft.Extensions.Options;
using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Common;

namespace QubaGarden.Infrastructure.Content;

/// <summary>Faylları diskdəki qovluğa yazır.</summary>
internal sealed class LocalMediaStorage(IOptions<MediaOptions> options) : IMediaStorage
{
    private const int BufferBytes = 81920;

    public async Task<long> SaveAsync(string name, Stream content, long maxBytes, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(content);

        var directory = Directory.CreateDirectory(options.Value.LocalPath);
        if (directory.EnumerateFiles().Sum(file => file.Length) >= options.Value.MaxTotalBytes)
        {
            throw new DomainException("Fayllar üçün ayrılmış yer dolub.");
        }

        var path = Path.Combine(directory.FullName, name);
        var partial = path + ".part";
        long total = 0;

        try
        {
            var file = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferBytes, useAsync: true);
            await using (file.ConfigureAwait(false))
            {
                var buffer = new byte[BufferBytes];
                int read;

                while ((read = await content.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
                {
                    total += read;
                    if (total > maxBytes)
                    {
                        throw new DomainException($"Fayl çox böyükdür. Ən çox {maxBytes / 1024 / 1024} MB olar.");
                    }

                    await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                }
            }

            // Yarımçıq fayl heç vaxt açıq ünvanda görünmür.
            File.Move(partial, path);
            return total;
        }
        catch
        {
            File.Delete(partial);
            throw;
        }
    }
}
