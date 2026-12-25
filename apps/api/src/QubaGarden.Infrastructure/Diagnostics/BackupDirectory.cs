using Microsoft.Extensions.Configuration;
using QubaGarden.Application.Abstractions;

namespace QubaGarden.Infrastructure.Diagnostics;

/// <summary><c>backup.sh</c>-ın yazdığı qovluq. <c>Bot:BackupsPath</c> yoxdursa (lokal), nüsxə də yoxdur.</summary>
internal sealed class BackupDirectory(IConfiguration configuration) : IBackupFiles
{
    public const string PathSetting = "Bot:BackupsPath";

    /// <summary>Adda vaxt var, ona görə ən böyük ad ən yenidir. Yarımçıq fayl <c>.part</c> ilə bitir.</summary>
    public BackupFile? GetLatest() =>
        configuration[PathSetting] is { Length: > 0 } path
            ? new DirectoryInfo(path).EnumerateFiles("qubagarden-*")
                .Where(file => file.Extension == ".backup")
                .OrderByDescending(file => file.Name, StringComparer.Ordinal)
                .Select(file => new BackupFile(file.Name, file.Length))
                .FirstOrDefault()
            : null;

    public Stream Open(BackupFile file) => File.OpenRead(Path.Combine(configuration[PathSetting]!, file.Name));
}
