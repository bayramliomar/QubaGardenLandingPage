import { useState, type FormEvent } from "react";
import { api, messageOf } from "../api";
import { t } from "../i18n";
import { Button, Field, Notice } from "../ui";

export function SignInPage({ onSignedIn }: { onSignedIn: () => void }) {
  const [password, setPassword] = useState("");
  const [code, setCode] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      await api.signIn(password, code);
      onSignedIn();
    } catch (reason) {
      setError(messageOf(reason));
      setCode("");
      setBusy(false);
    }
  };

  return (
    <main className="mx-auto flex min-h-dvh max-w-sm flex-col justify-center px-4 py-8">
      <img src="/logo.svg" alt="" className="mb-4 size-16" />
      <h1 className="mb-1 font-serif text-3xl text-forest">Quba Garden</h1>
      <p className="mb-8 text-soft">{t("İdarə paneli")}</p>
      <form onSubmit={submit} className="space-y-4">
        <Field label={t("Şifrə")} type="password" autoComplete="current-password" required autoFocus
          value={password} onChange={event => setPassword(event.target.value)} />
        <Field label={t("Google Authenticator kodu")} autoComplete="one-time-code" required maxLength={30}
          hint={t("Telefon yanınızda deyilsə, ehtiyat kodlardan birini yazın.")}
          value={code} onChange={event => setCode(event.target.value)} />
        {error && <Notice tone="error">{error}</Notice>}
        <Button type="submit" tone="primary" disabled={busy} className="w-full">{busy ? t("Yoxlanır…") : t("Daxil ol")}</Button>
      </form>
    </main>
  );
}
