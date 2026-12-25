import { useEffect, useRef, useState, type ButtonHTMLAttributes, type InputHTMLAttributes, type ReactNode } from "react";
import { t } from "./i18n";

const TONES = {
  primary: "bg-forest text-white hover:bg-forest/90",
  plain: "border border-line bg-white hover:bg-paper",
  danger: "bg-danger text-white hover:bg-danger/90",
};

export function Button({ tone = "plain", className = "", ...props }: ButtonHTMLAttributes<HTMLButtonElement> & { tone?: keyof typeof TONES }) {
  return (
    <button type="button" {...props}
      className={`inline-flex min-h-11 items-center justify-center gap-2 rounded-lg px-4 text-sm font-medium transition-colors disabled:opacity-50 ${TONES[tone]} ${className}`} />
  );
}

export function Field({ label, hint, ...props }: InputHTMLAttributes<HTMLInputElement> & { label: string; hint?: string }) {
  return (
    <label className="block">
      <span className="mb-1 block text-sm font-medium">{label}</span>
      <input {...props} className="min-h-11 w-full rounded-lg border border-line bg-white px-3 text-base" />
      {hint && <span className="mt-1 block text-sm text-soft">{hint}</span>}
    </label>
  );
}

export function Notice({ tone, children }: { tone: "error" | "success" | "info"; children: ReactNode }) {
  const color = { error: "border-danger/30 bg-danger/5 text-danger", success: "border-forest/30 bg-forest/5 text-forest", info: "border-gold/30 bg-gold/5" }[tone];
  return <div role={tone === "error" ? "alert" : "status"} className={`rounded-lg border px-4 py-3 text-sm ${color}`}>{children}</div>;
}

export function Dialog({ title, onClose, children }: { title: string; onClose: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => { ref.current?.showModal(); }, []);
  return (
    <dialog ref={ref} onClose={onClose} aria-label={title}
      className="m-auto w-[min(32rem,calc(100vw-2rem))] rounded-2xl bg-white p-6 text-ink backdrop:bg-black/50">
      <h2 className="mb-4 font-serif text-xl">{title}</h2>
      {children}
    </dialog>
  );
}

/** Counts down to `until` (ms since epoch) and offers to take the change back. */
export function UndoNotice({ text, until, onUndo, onElapsed }: { text: string; until: number; onUndo: () => Promise<void>; onElapsed: () => void }) {
  const secondsLeft = () => Math.max(0, Math.ceil((until - Date.now()) / 1000));
  const [seconds, setSeconds] = useState(secondsLeft);
  const [busy, setBusy] = useState(false);
  const elapsed = useRef(onElapsed);
  elapsed.current = onElapsed;

  useEffect(() => {
    const timer = window.setInterval(() => {
      const left = secondsLeft();
      setSeconds(left);
      if (left === 0) {
        window.clearInterval(timer);
        elapsed.current();
      }
    }, 500);
    return () => window.clearInterval(timer);
  }, [until]);

  return (
    <div role="status" className="flex flex-wrap items-center gap-3 rounded-lg border border-gold/40 bg-gold/5 px-4 py-3 text-sm">
      <span className="mr-auto tabular-nums">{t("{text}: {seconds} saniyə sonra tətbiq olunacaq.", { text, seconds })}</span>
      <Button disabled={busy || seconds === 0} onClick={() => { setBusy(true); void onUndo().finally(() => setBusy(false)); }}>{t("Geri al")}</Button>
    </div>
  );
}
