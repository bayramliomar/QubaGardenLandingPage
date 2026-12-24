using QubaGarden.Domain.Admin;
using Shouldly;

namespace QubaGarden.Domain.Tests.Admin;

public sealed class AdminAccountTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static AdminAccount Ready()
    {
        var account = AdminAccount.Create(Now);
        account.StartSetup("link", "acar", Now);
        account.CompleteSetup("sifre", 10, ["a", "b"]);
        return account;
    }

    [Fact]
    public void Besinci_sehv_cehd_15_deqiqe_baglayir()
    {
        var account = Ready();

        for (var i = 0; i < 4; i++)
        {
            account.RegisterFailure(Now);
        }

        account.IsLocked(Now).ShouldBeFalse();
        account.RegisterFailure(Now);
        account.IsLocked(Now.AddMinutes(14)).ShouldBeTrue();
        account.IsLocked(Now.AddMinutes(15)).ShouldBeFalse();
    }

    [Fact]
    public void Qurasdirma_linki_birdefelikdir_ve_30_deqiqe_yasayir()
    {
        var account = AdminAccount.Create(Now);
        account.StartSetup("link", "acar", Now);

        account.CanSetUp("basqa", Now).ShouldBeFalse();
        account.CanSetUp("link", Now.AddMinutes(30)).ShouldBeFalse();
        account.CanSetUp("link", Now.AddMinutes(29)).ShouldBeTrue();

        account.CompleteSetup("sifre", 1, []);
        account.CanSetUp("link", Now).ShouldBeFalse();
    }

    [Fact]
    public void Ehtiyat_kodu_bir_defe_isleyir()
    {
        var account = Ready();

        account.UseRecoveryCode("a").ShouldBeTrue();
        account.UseRecoveryCode("a").ShouldBeFalse();
        account.UseRecoveryCode("b").ShouldBeTrue();
    }

    [Fact]
    public void Baglanmis_hesabda_giris_melumati_qalmir()
    {
        var account = Ready();

        account.Disable();

        account.PasswordHash.ShouldBeNull();
        account.ProtectedTotpSecret.ShouldBeNull();
        account.RecoveryCodeHashes.ShouldBeEmpty();
    }

    [Fact]
    public void Giris_8_saat_istifadesiz_ve_24_saat_umumi_yasayir()
    {
        var session = AdminSession.Create("t", Now);
        session.IsActive(Now.AddHours(7)).ShouldBeTrue();
        session.IsActive(Now.AddHours(8)).ShouldBeFalse();

        session.Touch(Now.AddHours(7)).ShouldBeTrue();
        session.IsActive(Now.AddHours(14)).ShouldBeTrue();

        session.Touch(Now.AddHours(14));
        session.Touch(Now.AddHours(21));
        session.IsActive(Now.AddHours(24)).ShouldBeFalse();
    }
}
