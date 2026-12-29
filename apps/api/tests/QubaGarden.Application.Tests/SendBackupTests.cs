using QubaGarden.Application.Abstractions;
using QubaGarden.Application.Alerts;
using Shouldly;

namespace QubaGarden.Application.Tests;

/// <summary>Ehtiyat nüsxə sahibkara nə vaxt gedir və nə vaxt xəbərdarlıq gəlir.</summary>
public sealed class SendBackupTests
{
    private const long Owner = 42;

    private static readonly DateTimeOffset Now = new(2027, 1, 3, 20, 0, 0, TimeSpan.Zero);

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Time { get; set; } = Now;

        public override DateTimeOffset GetUtcNow() => Time;
    }

    private sealed class Files : IBackupFiles
    {
        public BackupFile? Latest { get; set; }

        public BackupFile? GetLatest() => Latest;

        public Stream Open(BackupFile file) => new MemoryStream([1, 2, 3]);
    }

    private sealed class Messenger : IBotMessenger
    {
        public bool IsDown { get; set; }

        public int Attempts { get; private set; }

        public List<string> Sent { get; } = [];

        public Task<long> SendAsync(long recipientId, string text, CancellationToken cancellationToken)
        {
            Sent.Add(text);
            return Task.FromResult(1L);
        }

        public Task<long> SendAsync(
            long recipientId, string text, IReadOnlyList<BotButton> buttons, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<long> SendMenuAsync(long recipientId, string text, IReadOnlyList<string> labels, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task AcknowledgeAsync(string buttonId, CancellationToken cancellationToken) => throw new NotSupportedException();

        /// <summary>Söhbətdə qalan nüsxələr: mesajın nömrəsi → fayl.</summary>
        public SortedDictionary<long, string> Chat { get; } = [];

        private long _next;

        public Task<bool> ReplaceFileAsync(
            long recipientId, long messageId, string name, Stream content, string caption, CancellationToken cancellationToken)
        {
            if (!Chat.ContainsKey(messageId))
            {
                return Task.FromResult(false);
            }

            Chat[messageId] = name;
            return Task.FromResult(true);
        }

        public Task<long> SendFileAsync(long recipientId, string name, Stream content, string caption, CancellationToken cancellationToken)
        {
            Attempts++;
            if (IsDown)
            {
                throw new BotMessengerException("Telegram sendDocument: HTTP 500");
            }

            Sent.Add(name);
            Chat[++_next] = name;
            return Task.FromResult(_next);
        }

        public Task<string> GetUsernameAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<IncomingMessage>> ReceiveAsync(long offset, TimeSpan wait, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task DeleteAsync(long recipientId, long messageId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task SetCommandsAsync(long recipientId, IReadOnlyList<BotCommand> commands, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private readonly Clock _clock = new();
    private readonly Files _files = new();
    private readonly Messenger _messenger = new();
    private readonly SendBackup _backup;

    public SendBackupTests() => _backup = new SendBackup(_files, _messenger, _clock);

    [Fact]
    public async Task Her_nusxe_bir_defe_gedir()
    {
        _files.Latest = new BackupFile("a.backup", 3);
        var state = await _backup.ExecuteAsync(null, Owner);
        state = await _backup.ExecuteAsync(state, Owner);

        _files.Latest = new BackupFile("b.backup", 3);
        await _backup.ExecuteAsync(state, Owner);

        _messenger.Sent.ShouldBe(["a.backup", "b.backup"]);
    }

    [Fact]
    public async Task Sohbetde_yalniz_son_uc_nusxe_qalir()
    {
        BackupState? state = null;
        foreach (var name in new[] { "a", "b", "c", "d", "e" })
        {
            _files.Latest = new BackupFile(name, 3);
            state = await _backup.ExecuteAsync(state, Owner);
        }

        _messenger.Chat.Values.ShouldBe(["d", "e", "c"]);

        // Ən köhnəsini (c) sahibkar özü silib: yenisi ayrıca mesajla gəlir.
        _messenger.Chat.Remove(3);
        _files.Latest = new BackupFile("f", 3);
        state = await _backup.ExecuteAsync(state, Owner);

        _messenger.Chat.Values.ShouldBe(["d", "e", "f"]);
        state.Messages.ShouldBe([1, 2, 4]);
    }

    [Fact]
    public async Task Sekkiz_gun_nusxe_yoxdursa_bir_defe_xeberdarliq_gelir()
    {
        var state = await _backup.ExecuteAsync(null, Owner);

        _clock.Time = Now + SendBackup.OverdueAfter;
        state = await _backup.ExecuteAsync(state, Owner);
        _messenger.Sent.ShouldBeEmpty();

        _clock.Time += TimeSpan.FromMinutes(1);
        state = await _backup.ExecuteAsync(state, Owner);
        state = await _backup.ExecuteAsync(state, Owner);
        _messenger.Sent.ShouldHaveSingleItem().ShouldContain("8 gündür");

        _files.Latest = new BackupFile("a.backup", 3);
        (await _backup.ExecuteAsync(state, Owner)).IsOverdue.ShouldBeFalse();
    }

    [Fact]
    public async Task Gonderilmeyen_nusxe_on_deqiqeden_sonra_yeniden_gonderilir()
    {
        _files.Latest = new BackupFile("a.backup", 3);
        _messenger.IsDown = true;
        await Should.ThrowAsync<BotMessengerException>(() => _backup.ExecuteAsync(null, Owner));

        _messenger.IsDown = false;
        await _backup.ExecuteAsync(null, Owner);
        _messenger.Attempts.ShouldBe(1);

        _clock.Time += SendBackup.RetryAfter;
        (await _backup.ExecuteAsync(null, Owner)).LastName.ShouldBe("a.backup");
    }

    [Fact]
    public async Task Cox_boyuk_nusxe_evezine_xeber_gelir()
    {
        _files.Latest = new BackupFile("a.backup", SendBackup.MaxSize + 1);

        await _backup.ExecuteAsync(null, Owner);

        _messenger.Attempts.ShouldBe(0);
        _messenger.Sent.ShouldHaveSingleItem().ShouldContain("yalnız serverdə qaldı");
    }
}
