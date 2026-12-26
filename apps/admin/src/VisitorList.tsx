import { useEffect, useState } from "react";
import { ChevronDown } from "lucide-react";
import { api, messageOf, type CountryCount, type Visit } from "./api";
import { formatMoment } from "./dates";
import { t, translateServer } from "./i18n";
import { Notice } from "./ui";
import { clock, visitorsOf, type Visitor } from "./visitors";

/** The server sends no more visits than this. */
const MAX_VISITS = 300;
const ALL = "all";
const FLOORS = { floor1: "1-ci mərtəbə", floor2: "2-ci mərtəbə", whole: "Bütöv ev" } as const;

const duration = (seconds: number) =>
  seconds < 60 ? t("{seconds} san", { seconds }) : t("{minutes} dəq {seconds} san", { minutes: Math.floor(seconds / 60), seconds: seconds % 60 });

/** Every person apart: how long they stayed, what they looked at and what they pressed. */
export function VisitorList({ period, countries, country, onCountry }: {
  period: number; countries: CountryCount[]; country: string | null; onCountry: (code: string | null) => void;
}) {
  const [visits, setVisits] = useState<Visit[] | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    let current = true;
    setError("");
    setVisits(null);
    api.visits(period, country).then(
      loaded => { if (current) setVisits(loaded); },
      reason => { if (current) setError(messageOf(reason)); },
    );
    return () => { current = false; };
  }, [period, country]);

  return (
    <section id="visitors" className="scroll-mt-20 rounded-xl border border-line bg-white p-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="font-semibold">{t("Ziyarətçilər")}</h2>
        <select value={country ?? ALL} onChange={event => onCountry(event.target.value === ALL ? null : event.target.value)} aria-label={t("Ölkə")}
          className="min-h-11 rounded-lg border border-line bg-white px-3 text-sm">
          <option value={ALL}>{t("Bütün ölkələr")}</option>
          {countries.map(({ code, name, count }) => <option key={code} value={code}>{translateServer(name)} ({count})</option>)}
        </select>
      </div>
      <p className="mt-1 text-sm text-soft">{t("Birinin üstünə basın: nə qədər qalıb, nəyə baxıb və nəyə basıb.")}</p>
      {error && <div className="mt-3"><Notice tone="error">{error}</Notice></div>}
      {!visits && !error && <p className="mt-3 text-soft">{t("Yüklənir…")}</p>}
      {visits && (
        <>
          <ul className="mt-3 divide-y divide-line text-sm">{visitorsOf(visits).map(visitor => <Person key={visitor.key} visitor={visitor} />)}</ul>
          {visits.length === 0 && <p className="mt-3 text-sm text-soft">{t("Hələ yoxdur.")}</p>}
          {visits.length === MAX_VISITS && <p className="mt-3 text-sm text-soft">{t("Göstərilir: son {count} giriş.", { count: MAX_VISITS })}</p>}
          <p className="mt-3 text-xs text-soft">{t("Eyni IP ünvanından gələnlər bir nəfər kimi göstərilir. Ünvan 30 gündən sonra silinir, ondan sonra hər giriş ayrıca görünür.")}</p>
        </>
      )}
    </section>
  );
}

function Person({ visitor: { country, address, seconds, visits } }: { visitor: Visitor }) {
  return (
    <li>
      <details className="group">
        <summary className="flex min-h-12 cursor-pointer list-none items-center gap-x-4 py-2 [&::-webkit-details-marker]:hidden">
          <span className="flex flex-1 flex-wrap items-baseline gap-x-4 gap-y-0.5">
            <span className="font-medium">{translateServer(country)}</span>
            <span className="tabular-nums">{seconds > 0 ? duration(seconds) : t("Açıb dərhal çıxıb")}</span>
            {visits.length > 1 && <span className="text-soft">{t("Giriş: {count}", { count: visits.length })}</span>}
            <time className="text-soft tabular-nums sm:ml-auto">{formatMoment(visits[0].startedAt)}</time>
          </span>
          <ChevronDown className="size-4 shrink-0 text-soft transition-transform group-open:rotate-180" aria-hidden />
        </summary>
        <div className="space-y-4 pb-4">
          {visits.map(visit => <Journey key={visit.id} visit={visit} />)}
          {address && <p className="text-xs text-soft">IP: <span className="break-all font-mono">{address}</span></p>}
        </div>
      </details>
    </li>
  );
}

function Journey({ visit: { startedAt, seconds, actions, steps } }: { visit: Visit }) {
  return (
    <div className="rounded-lg bg-paper p-3">
      <p className="text-soft tabular-nums">{formatMoment(startedAt)} · {duration(seconds)}</p>
      {steps.length > 0 ? (
        <ol className="mt-2 space-y-1.5">
          {steps.map((step, index) => (
            <li key={index} className="flex gap-3">
              <span className="w-10 shrink-0 text-right text-soft tabular-nums">{clock(step.at)}</span>
              <span className={step.seconds === null ? "font-medium text-forest" : ""}>
                {translateServer(step.name)}{step.floor && `: ${t(FLOORS[step.floor])}`}
                {step.seconds !== null && <span className="text-soft"> · {duration(step.seconds)}</span>}
              </span>
            </li>
          ))}
        </ol>
      ) : (
        <>
          <p className="mt-1">{actions.length > 0 ? actions.map(action => translateServer(action)).join(", ") : t("Heç nəyə basmayıb.")}</p>
          {seconds > 0 && <p className="mt-1 text-xs text-soft">{t("Bu girişdə addımların sırası hələ yazılmırdı.")}</p>}
        </>
      )}
    </div>
  );
}
