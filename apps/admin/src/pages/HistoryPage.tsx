import { useEffect, useState, type ReactNode } from "react";
import { api, messageOf, type HistoryEntry } from "../api";
import { formatMoment } from "../dates";
import { t, type Text } from "../i18n";
import { unitName, withSectionName } from "../names";
import { Notice } from "../ui";

const ACTIONS: Record<string, Text> = {
  "block.created": "Gün bağlandı",
  "block.removed": "Gün açıldı",
  "content.updated": "Saytın məzmunu dəyişdi",
  "texts.updated": "Saytın mətni dəyişdi",
  "assistant.updated": "Söhbət botunun qaydaları dəyişdi",
  "media.uploaded": "Fayl yükləndi",
  "admin.signed_in": "Panelə giriş",
  "block.undone": "Bağlama geri alındı",
  "admin.sign_in_failed": "Uğursuz giriş cəhdi",
  "admin.sign_in_locked": "5 uğursuz cəhd, giriş 15 dəqiqəlik bağlandı",
  "admin.address_blocked": "3 uğursuz cəhd, internet ünvanı bloklandı",
  "admin.address_unblocked": "İnternet ünvanı blokdan çıxarıldı",
  "admin.signed_out": "Paneldən çıxış",
  "admin.signed_out_everywhere": "Bütün cihazlardan çıxış",
  "admin.setup_link_created": "Quraşdırma linki yaradıldı",
  "admin.setup_completed": "Şifrə quruldu",
  "admin.locked": "Giriş təcili bağlandı",
  "export_token.issued": "Platforma linki yaradıldı",
};

export function HistoryPage({ children }: { children: ReactNode }) {
  const [entries, setEntries] = useState<HistoryEntry[] | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    api.history().then(setEntries, reason => setError(messageOf(reason)));
  }, []);

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="font-serif text-2xl">{t("Son 100 hadisə")}</h1>
        {children}
      </div>
      {error && <Notice tone="error">{error}</Notice>}
      <ul className="divide-y divide-line rounded-xl border border-line bg-white">
        {entries?.map((entry, index) => (
          <li key={`${entry.occurredAt}-${index}`} className="flex flex-wrap items-baseline gap-x-4 gap-y-1 px-4 py-3 text-sm">
            <time className="w-36 text-soft tabular-nums">{formatMoment(entry.occurredAt)}</time>
            <span className={`font-medium ${(entry.action.startsWith("admin.sign_in_") || entry.action === "admin.address_blocked") ? "text-danger" : ""}`}>{entry.action in ACTIONS ? t(ACTIONS[entry.action]) : entry.action}</span>
            <span className="min-w-0 break-words text-soft">
              {[entry.unit && unitName(entry.unit), withSectionName(entry.details).replace(/ mətn$/, ` ${t("mətn")}`), entry.actor].filter(Boolean).join(" · ")}
            </span>
          </li>
        ))}
      </ul>
    </div>
  );
}
