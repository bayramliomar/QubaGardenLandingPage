import { useEffect, useState } from "react";
import { api, messageOf, type Stats, type VisitDay } from "../api";
import { addDays, formatDay, monthNames, nightsBetween, weekdayNames } from "../dates";
import { t, translateServer } from "../i18n";
import { StockChart, type Point } from "../StockChart";
import { Notice } from "../ui";
import { VisitorList } from "../VisitorList";

const PERIODS = [
  { days: 1, label: "Bu gün" },
  { days: 7, label: "7 gün" },
  { days: 30, label: "30 gün" },
  { days: 90, label: "3 ay" },
  { days: 365, label: "1 il" },
  { days: 1825, label: "Hamısı" },
] as const;

const SEASONS = ["Qış", "Yaz", "Yay", "Payız"] as const;

const weekdayOf = (day: string) => (new Date(`${day}T00:00:00Z`).getUTCDay() + 6) % 7;
const monthOf = (day: string) => Number(day.slice(5, 7)) - 1;
const seasonOf = (day: string) => Math.floor(((monthOf(day) + 1) % 12) / 3);
const duration = (seconds: number) => (seconds < 60 ? t("{seconds} san", { seconds }) : t("{minutes} dəq {seconds} san", { minutes: Math.floor(seconds / 60), seconds: seconds % 60 }));

/** Every day of the period; the server leaves out the days nobody came. */
function fillDays(start: string, end: string, days: VisitDay[]): VisitDay[] {
  const people = new Map(days.map(({ day, people }) => [day, people]));
  return Array.from({ length: nightsBetween(start, end) }, (_, index) => {
    const day = addDays(start, index);
    return { day, people: people.get(day) ?? 0 };
  });
}

const sum = (days: VisitDay[]) => days.reduce((total, { people }) => total + people, 0);

/** Days up to 3 months, weeks up to a year, months beyond: more points would be noise. */
function toPoints(stats: Stats): Point[] {
  const days = fillDays(stats.countedSince ?? stats.start, stats.end, stats.days);
  const length = nightsBetween(stats.start, stats.end);

  if (days.length > 365) {
    // A month begun in the middle would look like a rise out of nothing.
    const months = [...new Set(days.map(({ day }) => day.slice(0, 7)))].filter(month => `${month}-01` >= days[0].day);
    const nameOf = (month: string) => `${monthNames()[monthOf(`${month}-01`)]} ${month.slice(0, 4)}`;
    return months.map((month, index) => ({
      label: index === months.length - 1 ? t("{month} (hələ bitməyib)", { month: nameOf(month) }) : nameOf(month),
      value: sum(days.filter(({ day }) => day.startsWith(month))),
      previous: null,
    }));
  }

  const previous = stats.previous && fillDays(addDays(stats.start, -length), stats.start, stats.previousDays);
  const size = days.length > 90 ? 7 : 1;
  const points: Point[] = [];
  // Whole weeks counted back from today; the few days left over at the start would look like a fall.
  for (let end = days.length; end >= size; end -= size) {
    const [, month, date] = days[end - size].day.split("-");
    points.unshift({
      label: size === 1 ? `${date}.${month}` : t("{day} həftəsi", { day: `${date}.${month}` }),
      value: sum(days.slice(end - size, end)),
      previous: previous && sum(previous.slice(end - size, end)),
    });
  }
  return points;
}

/** Average people a day in each group; `null` when the period has no such day. */
function averages(days: VisitDay[], names: string[], groupOf: (day: string) => number) {
  return names.map((name, index) => {
    const group = days.filter(({ day }) => groupOf(day) === index);
    return { name, value: group.length ? Math.round((sum(group) / group.length) * 10) / 10 : null };
  });
}

/** With `onPick` a row can be pressed. */
function Bars({ title, note, items, onPick }: { title: string; note?: string; items: { name: string; value: number | null }[]; onPick?: (index: number) => void }) {
  const max = Math.max(1, ...items.map(({ value }) => value ?? 0));
  return (
    <section className="rounded-xl border border-line bg-white p-4">
      <h2 className="font-semibold">{title}</h2>
      {note && <p className="text-sm text-soft">{note}</p>}
      {items.length === 0 && <p className="mt-3 text-sm text-soft">{t("Hələ yoxdur.")}</p>}
      <ul className="mt-3 space-y-2 text-sm">
        {items.map(({ name, value }, index) => (
          <li key={name} className="relative">
            <div className="flex justify-between gap-3">
              {onPick ? <button type="button" onClick={() => onPick(index)} className="underline decoration-line underline-offset-4 after:absolute after:-inset-y-1 after:inset-x-0 hover:text-forest">{name}</button> : <span>{name}</span>}
              <span className="tabular-nums">{value ?? "—"}</span>
            </div>
            <div className="mt-1 h-1.5 rounded-full bg-paper"><div className="h-full rounded-full bg-forest" style={{ width: `${((value ?? 0) / max) * 100}%` }} /></div>
          </li>
        ))}
      </ul>
    </section>
  );
}

function Total({ label, value, detail }: { label: string; value: string | number; detail?: string }) {
  return (
    <div className="rounded-xl border border-line bg-white p-4">
      <p className="text-sm text-soft">{label}</p>
      <p className="font-serif text-2xl tabular-nums">{value}</p>
      {detail && <p className="text-sm text-soft">{detail}</p>}
    </div>
  );
}

function Change({ stats, days }: { stats: Stats; days: number }) {
  if (!stats.previous) return <span className="text-sm text-soft">{t("Müqayisə üçün əvvəlki dövrün məlumatı hələ yoxdur.")}</span>;
  // Today is not over yet, so a percentage would always look like a fall in the morning.
  if (days === 1) return <span className="text-sm text-soft">{t("Dünən: {count} nəfər", { count: stats.previous.people })}</span>;
  if (stats.changePercent === null) return <span className="text-sm text-soft">{t("Əvvəlki dövrdə ziyarətçi olmayıb.")}</span>;
  const falling = stats.changePercent < 0;
  return (
    <span className={`font-medium ${falling ? "text-danger" : "text-forest"}`}>
      {falling ? "▼" : "▲"} {Math.abs(stats.changePercent)}% <span className="text-sm font-normal text-soft">{t("əvvəlki {days} günə görə", { days })}</span>
    </span>
  );
}

export function StatsPage() {
  const [period, setPeriod] = useState(30);
  const [loaded, setLoaded] = useState<{ period: number; stats: Stats } | null>(null);
  const [error, setError] = useState("");
  const [country, setCountry] = useState<string | null>(null);

  useEffect(() => {
    let current = true;
    setError("");
    setCountry(null);
    api.stats(period).then(
      stats => { if (current) setLoaded({ period, stats }); },
      reason => { if (current) setError(messageOf(reason)); },
    );
    return () => { current = false; };
  }, [period]);

  const stats = loaded?.period === period ? loaded.stats : null;
  const days = stats ? fillDays(stats.countedSince ?? stats.start, stats.end, stats.days) : [];
  const points = stats ? toPoints(stats) : [];

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="font-serif text-2xl">{t("Statistika")}</h1>
        <div role="group" aria-label={t("Dövr")} className="flex flex-wrap gap-1">
          {PERIODS.map(({ days: count, label }) => (
            <button key={count} type="button" aria-pressed={period === count} onClick={() => setPeriod(count)}
              className={`min-h-11 rounded-lg px-3 text-sm font-medium ${period === count ? "bg-forest text-white" : "text-soft hover:text-ink"}`}>{t(label)}</button>
          ))}
        </div>
      </div>
      {error && <Notice tone="error">{error}</Notice>}
      {!stats && !error && <p className="text-soft">{t("Yüklənir…")}</p>}
      {stats && stats.ownerVisits > 0 && <p className="text-sm text-soft">{t("Sizin öz girişləriniz sayılmır: {count}. Panelə girdiyiniz internetdən açılan sayt sizin sayılır.", { count: stats.ownerVisits })}</p>}
      {stats && stats.totals.visits === 0 && <Notice tone="info">{t("Bu dövrdə sayta giriş qeydə alınmayıb.")}</Notice>}
      {stats && stats.totals.visits > 0 && (
        <>
          <section className="rounded-xl border border-line bg-white p-4">
            <p className="font-serif text-4xl tabular-nums">{stats.totals.people} <span className="text-xl">{t("nəfər")}</span></p>
            <Change stats={stats} days={period} />
            {stats.countedSince && <p className="text-sm text-soft">{t("Sayılma {day} tarixindən başlayıb.", { day: formatDay(stats.countedSince) })}</p>}
            {points.length > 1 && <div className="mt-4"><StockChart key={period} points={points} rising={(stats.changePercent ?? 0) >= 0} /></div>}
          </section>
          <div className="grid gap-4 sm:grid-cols-2">
            <Total label={t("Sayt açılıb")} value={t("{count} dəfə", { count: stats.totals.visits })} detail={t("Eyni adam bir neçə dəfə aça bilər")} />
            <Total label={t("Saytda orta vaxt")} value={duration(stats.totals.averageSeconds)} />
          </div>
          <div className="grid gap-4 md:grid-cols-2">
            <Bars title={t("Ölkələr")} note={t("Nəfər")} items={stats.countries.map(({ name, count }) => ({ name: translateServer(name), value: count }))}
              onPick={index => { setCountry(stats.countries[index].code); document.getElementById("visitors")?.scrollIntoView({ behavior: "smooth" }); }} />
            <Bars title={t("Saytda nə ediblər")} note={t("Neçə girişdə")} items={stats.actions.map(({ name, count }) => ({ name: translateServer(name), value: count }))} />
          </div>
          <VisitorList period={period} countries={stats.countries} country={country} onCountry={setCountry} />
          <div className="grid gap-4 md:grid-cols-2">
            {period >= 7 && <Bars title={t("Həftənin günləri")} note={t("Gündə orta hesabla nəfər")} items={averages(days, weekdayNames(), weekdayOf)} />}
            {period >= 365 && <Bars title={t("Fəsillər")} note={t("Gündə orta hesabla nəfər")} items={averages(days, SEASONS.map(season => t(season)), seasonOf)} />}
            {period >= 365 && <Bars title={t("Aylar")} note={t("Gündə orta hesabla nəfər")} items={averages(days, monthNames(), monthOf)} />}
          </div>
        </>
      )}
    </div>
  );
}
