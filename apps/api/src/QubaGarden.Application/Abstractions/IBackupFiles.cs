namespace QubaGarden.Application.Abstractions;

public sealed record BackupFile(string Name, long Size);

/// <summary>Serverin hazırladığı kilidli ehtiyat nüsxələr. Bot onları aça bilmir — açar serverdə deyil.</summary>
public interface IBackupFiles
{
    /// <summary>Nüsxə yoxdursa <c>null</c>.</summary>
    BackupFile? GetLatest();

    Stream Open(BackupFile file);
}
