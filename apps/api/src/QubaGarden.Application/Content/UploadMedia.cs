using QubaGarden.Application.Abstractions;
using QubaGarden.Domain.Audit;
using QubaGarden.Domain.Common;
using QubaGarden.Domain.Content;

namespace QubaGarden.Application.Content;

/// <summary>Faylı yoxlayıb saxlayır. Növ ada və ya başlığa görə yox, <b>məzmuna görə</b> təyin edilir.</summary>
public sealed class UploadMedia(IMediaStorage storage, ISiteContentStore store, TimeProvider timeProvider)
{
    public const long MaxImageBytes = 10 * 1024 * 1024;

    public const long MaxVideoBytes = 300 * 1024 * 1024;

    private const int HeaderLength = 12;

    public async Task<MediaAsset> ExecuteAsync(Stream content, string actor, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var header = new byte[HeaderLength];
        var read = await content.ReadAtLeastAsync(header, HeaderLength, throwOnEndOfStream: false, cancellationToken)
            .ConfigureAwait(false);

        var (kind, extension) = Detect(header.AsSpan(0, read))
            ?? throw new DomainException("Yalnız JPG, PNG, WebP şəkil və MP4 video qəbul edilir.");

        var now = timeProvider.GetUtcNow();
        var id = Guid.CreateVersion7(now);

        // Ad serverdə yaranır: istifadəçinin fayl adı heç yerə düşmür.
        var name = $"{id:N}{extension}";
        var size = await storage
            .SaveAsync(name, new PrefixedStream(header, content), kind == MediaKind.Image ? MaxImageBytes : MaxVideoBytes, cancellationToken)
            .ConfigureAwait(false);

        var asset = MediaAsset.Create(id, kind, name, size, now);
        await store.AddMediaAsync(asset, AuditEntry.Record("media.uploaded", actor, name, now), cancellationToken)
            .ConfigureAwait(false);

        return asset;
    }

    private static (MediaKind Kind, string Extension)? Detect(ReadOnlySpan<byte> header)
    {
        if (header.Length < HeaderLength)
        {
            return null;
        }

        if (header.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return (MediaKind.Image, ".jpg");
        }

        if (header.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return (MediaKind.Image, ".png");
        }

        if (header.StartsWith("RIFF"u8) && header[8..].StartsWith("WEBP"u8))
        {
            return (MediaKind.Image, ".webp");
        }

        // HEIC və AVIF də "ftyp" ilə başlayır; MOV isə hər brauzerdə açılmır.
        ReadOnlySpan<byte> brand = header[8..];
        var isMp4 = header[4..].StartsWith("ftyp"u8)
            && (brand.StartsWith("isom"u8) || brand.StartsWith("iso2"u8) || brand.StartsWith("iso4"u8)
                || brand.StartsWith("iso5"u8) || brand.StartsWith("iso6"u8) || brand.StartsWith("mp41"u8)
                || brand.StartsWith("mp42"u8) || brand.StartsWith("avc1"u8) || brand.StartsWith("M4V "u8));

        return isMp4 ? (MediaKind.Video, ".mp4") : null;
    }

    /// <summary>Yoxlamaq üçün oxunmuş baytları axının əvvəlinə qaytarır.</summary>
    private sealed class PrefixedStream(byte[] prefix, Stream rest) : Stream
    {
        private int _offset;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (_offset == prefix.Length)
            {
                return await rest.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            }

            var count = Math.Min(buffer.Length, prefix.Length - _offset);
            prefix.AsMemory(_offset, count).CopyTo(buffer);
            _offset += count;
            return count;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override void Flush() => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
