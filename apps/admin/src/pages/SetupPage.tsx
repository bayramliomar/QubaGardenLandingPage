import { useEffect, useMemo, useState, type FormEvent } from "react";
import qrcode from "qrcode-generator";
import { api, messageOf } from "../api";
import { t } from "../i18n";
import { Button, Field, Notice } from "../ui";

const MIN_PASSWORD = 12;

/** Drawn as one SVG path so that the secret never leaves the page. */
function QrCode({ text }: { text: string }) {
  const { path, size } = useMemo(() => {
    const qr = qrcode(0, "M");
    qr.addData(text);
    qr.make();
    const count = qr.getModuleCount();
    let squares = "";
    for (let row = 0; row < count; row++) {
      for (let column = 0; column < count; column++) {
        if (qr.isDark(row, column)) squares += `M${column + 4} ${row + 4}h1v1h-1z`;
      }
    }
    return { path: squares, size: count + 8 };
  }, [text]);
  return (
    <svg viewBox={`0 0 ${size} ${size}`} shapeRendering="crispEdges" role="img" aria-label={t("Authenticator üçün QR kod")} className="mx-auto w-56 bg-white">
      <path d={path} />
    </svg>
  );
}

export function SetupPage() {
  const [token] = useState(() => window.location.hash.slice(1));
  const [secret, setSecret] = useState("");
  const [password, setPassword] = useState("");
  const [repeat, setRepeat] = useState("");
  const [code, setCode] = useState("");
  const [recoveryCodes, setRecoveryCodes] = useState<string[]>([]);
  const [linkError, setLinkError] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    let current = true;
    api.beginSetup(token).then(
      result => { if (current) setSecret(result.secret); },
      reason => { if (current) setLinkError(messageOf(reason)); },
    );
    return () => { current = false; };
  }, [token]);

  const copySecret = () =>
    navigator.clipboard.writeText(secret).then(() => setCopied(true), () => setError(t("Kopyalanmadı. Açarı əl ilə seçin.")));

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (password !== repeat) {
      setError(t("İki şifrə eyni deyil."));
      return;
    }
    setBusy(true);
    setError("");
    try {
      const result = await api.completeSetup(token, password, code);
      window.history.replaceState(null, "", "/setup");
      setRecoveryCodes(result.recoveryCodes);
    } catch (reason) {
      setError(messageOf(reason));
    } finally {
      setBusy(false);
    }
  };

  if (recoveryCodes.length > 0) {
    return (
      <main className="mx-auto max-w-md space-y-5 px-4 py-10">
        <h1 className="font-serif text-3xl text-forest">{t("Hazırdır")}</h1>
        <p>{t("Bunlar ehtiyat kodlardır. Telefonunuz itsə, onlarla girəcəksiniz. Hər kod bir dəfə işləyir.")}</p>
        <ul className="grid grid-cols-1 gap-2 rounded-lg border border-line bg-white p-4 font-mono sm:grid-cols-2">
          {recoveryCodes.map(recovery => <li key={recovery}>{recovery}</li>)}
        </ul>
        <Notice tone="info">{t("Kodları indi kağıza yazın. Onlar bir daha göstərilməyəcək.")}</Notice>
        <Button tone="primary" className="w-full" onClick={() => window.location.assign("/")}>{t("Yazdım, girişə keç")}</Button>
      </main>
    );
  }

  return (
    <main className="mx-auto max-w-md space-y-6 px-4 py-10">
      <h1 className="font-serif text-3xl text-forest">{t("Girişin qurulması")}</h1>
      {linkError && <Notice tone="error">{linkError}</Notice>}
      {!secret && !linkError && <p className="text-soft">{t("Yüklənir…")}</p>}
      {secret && (
        <form onSubmit={submit} className="space-y-6">
          <section className="space-y-4">
            <h2 className="font-semibold">{t("1. Şifrə seçin")}</h2>
            <Field label={t("Yeni şifrə")} type="password" autoComplete="new-password" required minLength={MIN_PASSWORD}
              hint={t("Ən azı {count} simvol. Başqa yerdə işlətmədiyiniz şifrə olsun.", { count: MIN_PASSWORD })}
              value={password} onChange={event => setPassword(event.target.value)} />
            <Field label={t("Şifrəni təkrar yazın")} type="password" autoComplete="new-password" required
              value={repeat} onChange={event => setRepeat(event.target.value)} />
          </section>
          <section className="space-y-3">
            <h2 className="font-semibold">{t("2. Google Authenticator-a əlavə edin")}</h2>
            <p className="text-sm text-soft">{t("Telefonda Google Authenticator-u açın, + işarəsinə basıb bu kodu skan edin.")}</p>
            <QrCode text={`otpauth://totp/Quba%20Garden:admin?secret=${secret}&issuer=Quba%20Garden`} />
            <p className="break-all text-center text-sm text-soft">{t("Bu səhifəni telefonda açmısınızsa, açarı (setup key) kopyalayın və Google Authenticator-da + → “Enter a setup key” seçin:")}<br /><span className="font-mono text-ink">{secret}</span></p>
            <Button type="button" className="w-full" onClick={copySecret}>{copied ? t("Kopyalandı") : t("Açarı kopyala")}</Button>
          </section>
          <section className="space-y-4">
            <h2 className="font-semibold">{t("3. Tətbiqin göstərdiyi kodu yazın")}</h2>
            <Field label={t("6 rəqəmli kod")} inputMode="numeric" autoComplete="one-time-code" required maxLength={7}
              value={code} onChange={event => setCode(event.target.value)} />
          </section>
          {error && <Notice tone="error">{error}</Notice>}
          <Button type="submit" tone="primary" disabled={busy} className="w-full">{busy ? t("Yoxlanır…") : t("Bitir")}</Button>
        </form>
      )}
    </main>
  );
}
