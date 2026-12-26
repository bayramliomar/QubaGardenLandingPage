import { useCallback, useEffect, useMemo, useState } from "react";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { api, HOLD_MS, messageOf, type Block, type Closure, type Dates, type Impact, type Unit, type UnitCalendar } from "../api";
import { addDays, formatDay, monthCells, monthNames, nightsBetween, toKey, today, weekdayNames } from "../dates";
import { t } from "../i18n";
import { channelName, unitName } from "../names";
import { Button, Dialog, Field, Notice, UndoNotice } from "../ui";

const UNITS: Unit[] = ["floor1", "floor2", "wholeHouse"];

const LEGEND = [
  { id: "manual", label: "Siz bağlamısınız", color: "bg-forest text-white" },
  { id: "airbnb", label: "Airbnb", color: "bg-[#c13550] text-white" },
  { id: "booking", label: "Booking.com", color: "bg-[#1d4f9e] text-white" },
  { id: "vrbo", label: "VRBO", color: "bg-[#6a3d9a] text-white" },
  { id: "closed", label: "Platformada bağlıdır", color: "bg-[#6b6b6b] text-white" },
] as const;

/** A block, or a closed day whose reservation is not known. */
type Taken = Block | Closure;
const isKnown = (taken: Taken): taken is Block => "manual" in taken;

const colorOf = (taken: Taken) => LEGEND.find(item => item.id === (isKnown(taken) ? (taken.manual ? "manual" : taken.channel) : "closed"))?.color ?? "bg-ink text-white";
const sourceOf = (taken: Taken) => (isKnown(taken) && taken.manual ? t("Siz") : channelName(taken.channel ?? "direct"));

const formatDays = (first: string, last: string) => (first === last ? formatDay(first) : `${formatDay(first)} – ${formatDay(last)}`);

interface Waiting { id: number; action: "close" | "open"; dates: Dates; until: number }
interface Selection { start: string; last: string }

export function CalendarPage() {
  const [unit, setUnit] = useState<Unit>("floor1");
  const [month, setMonth] = useState(() => { const [y, m] = today().split("-").map(Number); return { year: y, index: m - 1 }; });
  const [calendars, setCalendars] = useState<UnitCalendar[] | null>(null);
  const [selection, setSelection] = useState<Selection | null>(null);
  const [action, setAction] = useState<"close" | "open" | null>(null);
  const [error, setError] = useState("");
  const [done, setDone] = useState("");
  const [waiting, setWaiting] = useState<Waiting[]>([]);

  const from = toKey(month.year, month.index, 1);
  const to = toKey(month.year, month.index + 1, 1);

  const load = useCallback(async () => {
    try {
      setCalendars(await api.calendar(from, to));
      setError("");
    } catch (reason) {
      // Old days must not stay on screen as if they were current.
      setCalendars(null);
      setError(messageOf(reason));
    }
  }, [from, to]);
  useEffect(() => { void load(); }, [load]);

  const blocksByDay = useMemo(() => {
    const days = new Map<string, Taken[]>();
    const shown = calendars?.find(calendar => calendar.unit === unit);
    // Known reservations first: the first one gives the day its colour.
    for (const block of shown ? [...shown.blocks, ...shown.closures] : []) {
      for (let day = block.start < from ? from : block.start; day < block.end && day < to; day = addDays(day, 1)) {
        days.set(day, [...(days.get(day) ?? []), block]);
      }
    }
    return days;
  }, [calendars, unit, from, to]);

  const pick = (day: string) => {
    setDone("");
    setSelection(current =>
      current && current.start === current.last && day > current.start ? { start: current.start, last: day } : { start: day, last: day });
  };
  const shift = (by: number) => {
    setCalendars(null);
    setMonth(({ year, index }) => ({ year: year + Math.floor((index + by) / 12), index: (index + by + 12) % 12 }));
  };

  const forget = (id: number) => setWaiting(current => current.filter(item => item.id !== id));
  const undo = async ({ id, dates: undone }: Waiting) => {
    try {
      await api.undo(undone);
      setDone(t("Geri alındı. Saytda və platformalarda heç nə dəyişmədi."));
    } catch (reason) {
      setError(messageOf(reason));
    }
    forget(id);
    await load();
  };

  const dates: Dates | null = selection && { unit, start: selection.start, end: addDays(selection.last, 1) };
  const firstBlocks = selection && selection.start === selection.last ? blocksByDay.get(selection.start) : undefined;

  return (
    <div className="space-y-5">
      <h1 className="font-serif text-2xl">{t("Təqvim")}</h1>
      <div role="group" aria-label={t("Bölmə")} className="grid grid-cols-3 rounded-xl border border-line bg-white p-1">
        {UNITS.map(id => (
          <button key={id} type="button" aria-pressed={unit === id} onClick={() => { setUnit(id); setSelection(null); setDone(""); }}
            className={`min-h-11 rounded-lg px-1 text-sm font-medium ${unit === id ? "bg-forest text-white" : "text-soft hover:text-ink"}`}>
            {unitName(id)}
          </button>
        ))}
      </div>

      {error && <Notice tone="error">{error}</Notice>}
      {done && <Notice tone="success">{done}</Notice>}
      {waiting.map(item => (
        <UndoNotice key={item.id} until={item.until} onUndo={() => undo(item)} onElapsed={() => { forget(item.id); void load(); }}
          text={`${unitName(item.dates.unit)}, ${formatDays(item.dates.start, addDays(item.dates.end, -1))}: ${item.action === "close" ? t("bağlama") : t("açma")}`} />
      ))}

      <section className="rounded-2xl border border-line bg-white p-3 sm:p-5">
        <div className="mb-3 flex items-center justify-between">
          <button type="button" aria-label={t("Əvvəlki ay")} onClick={() => shift(-1)} disabled={from <= today()} className="flex size-11 items-center justify-center disabled:opacity-25"><ChevronLeft /></button>
          <h2 className="text-lg font-semibold">{monthNames()[month.index]} {month.year}</h2>
          <button type="button" aria-label={t("Növbəti ay")} onClick={() => shift(1)} className="flex size-11 items-center justify-center"><ChevronRight /></button>
        </div>
        <div className="mb-1 grid grid-cols-7 gap-1 text-center text-xs text-soft">{weekdayNames().map(day => <span key={day}>{day}</span>)}</div>
        <div className={`grid grid-cols-7 gap-1 ${calendars ? "" : "opacity-40"}`}>
          {monthCells(month.year, month.index).map((day, index) => {
            if (!day) return <span key={`empty-${index}`} />;
            const blocks = blocksByDay.get(day);
            const selected = selection && day >= selection.start && day <= selection.last;
            const status = blocks ? `${t("bağlı")}, ${blocks.map(sourceOf).join(", ")}` : t("boş");
            return (
              <button key={day} type="button" disabled={!calendars || day < today()} onClick={() => pick(day)}
                aria-pressed={Boolean(selected)} aria-label={`${formatDay(day)}, ${status}`}
                className={`flex h-14 flex-col items-center justify-center rounded-lg text-sm disabled:opacity-35 sm:h-16 ${blocks ? colorOf(blocks[0]) : "bg-paper hover:bg-line"} ${selected ? "ring-3 ring-gold ring-offset-1" : ""}`}>
                <span className="font-medium">{Number(day.slice(8))}</span>
                {blocks && <span className="hidden text-[11px] sm:block">{sourceOf(blocks[0])}</span>}
              </button>
            );
          })}
        </div>
        <ul className="mt-4 flex flex-wrap gap-x-4 gap-y-2 text-sm text-soft">
          {LEGEND.map(item => <li key={item.id} className="flex items-center gap-2"><span className={`size-3 rounded ${item.color}`} aria-hidden />{item.id === "manual" || item.id === "closed" ? t(item.label) : item.label}</li>)}
        </ul>
      </section>

      {!selection && <p className="text-sm text-soft">{t("Günə basın. Bir neçə gün üçün əvvəl ilk günə, sonra son günə basın.")}</p>}
      {selection && dates && (
        <section aria-label={t("Seçilmiş günlər")} className="sticky bottom-3 flex flex-wrap items-center gap-3 rounded-2xl border border-gold/40 bg-white p-4 shadow-lg">
          <div className="mr-auto text-sm">
            <p className="font-semibold">{formatDays(selection.start, selection.last)}</p>
            <p className="text-soft">{unitName(unit)} · {t("Gecə: {count}", { count: nightsBetween(dates.start, dates.end) })}</p>
            {firstBlocks?.map((block, index) => (
              <p key={index} className="text-soft">{sourceOf(block)}{block.from !== unit && ` (${unitName(block.from)})`}{isKnown(block) && block.note && ` — ${block.note}`}</p>
            ))}
            {firstBlocks?.every(block => !isKnown(block)) && <p className="text-soft">{t("Bu gün platformada bağlıdır, amma kimin rezervasiyası olduğunu platforma yazmır.")}</p>}
          </div>
          <Button onClick={() => setAction("open")}>{t("Aç")}</Button>
          <Button tone="primary" onClick={() => setAction("close")}>{t("Bağla")}</Button>
        </section>
      )}

      {action && dates && (
        <ConfirmDialog action={action} dates={dates} onClose={() => setAction(null)}
          onDone={async isWaiting => {
            setAction(null);
            setSelection(null);
            setDone(isWaiting ? "" : t("Günlər açıldı."));
            if (isWaiting) setWaiting(current => [...current, { id: Date.now(), action, dates, until: Date.now() + HOLD_MS }]);
            await load();
          }} />
      )}
    </div>
  );
}

function ConfirmDialog({ action, dates, onClose, onDone }: {
  action: "close" | "open"; dates: Dates; onClose: () => void; onDone: (isWaiting: boolean) => Promise<void>;
}) {
  const [impact, setImpact] = useState<Impact | null>(null);
  const [note, setNote] = useState("");
  const [confirmed, setConfirmed] = useState(false);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const closing = action === "close";

  useEffect(() => {
    api.preview(dates).then(setImpact, reason => setError(messageOf(reason)));
    // The dialog is mounted anew for every selection.
  }, []);

  const run = async () => {
    setBusy(true);
    setError("");
    try {
      const answer = await api[action]({ ...dates, confirmed, note: note.trim() || undefined });
      await onDone(closing || Boolean(answer));
    } catch (reason) {
      setError(messageOf(reason));
      setBusy(false);
    }
  };

  return (
    <Dialog title={closing ? t("Günləri bağlayırsınız") : t("Günləri açırsınız")} onClose={onClose}>
      <div className="space-y-4">
        <p>
          <strong>{unitName(dates.unit)}</strong>: {t("gəliş {start}, çıxış {end}", { start: formatDay(dates.start), end: formatDay(dates.end) })} ({t("Gecə: {count}", { count: nightsBetween(dates.start, dates.end) })})
        </p>
        {impact && closing && (
          <div className="rounded-lg bg-paper p-3 text-sm">
            <p className="mb-1 font-medium">{t("Bunlar da bağlanacaq:")}</p>
            <ul className="list-inside list-disc">
              {impact.closedListings.map(listing => <li key={`${listing.channel}-${listing.unit}`}>{channelName(listing.channel)} — {unitName(listing.unit)}</li>)}
            </ul>
          </div>
        )}
        {impact?.alreadyOccupied && closing && <Notice tone="info">{t("Bu günlərin bir hissəsi artıq bağlıdır.")}</Notice>}
        {closing
          ? <Field label={t("Qeyd (istəsəniz)")} maxLength={500} value={note} onChange={event => setNote(event.target.value)} />
          : <p className="text-sm text-soft">{t("Yalnız paneldən bağladığınız günlər açılır. Airbnb, Booking.com və VRBO rezervasiyalarına toxunulmur.")}</p>}
        {impact?.needsExplicitApproval && (
          <label className="flex min-h-11 items-center gap-3 text-sm">
            <input type="checkbox" checked={confirmed} onChange={event => setConfirmed(event.target.checked)} className="size-5" />
            {t(closing ? "{count} gecənin hamısını bağlamağa əminəm" : "{count} gecənin hamısını açmağa əminəm", { count: impact.nights })}
          </label>
        )}
        {error && <Notice tone="error">{error}</Notice>}
        <div className="flex gap-2">
          <Button className="flex-1" onClick={onClose}>{t("Geri")}</Button>
          <Button className="flex-1" tone={closing ? "primary" : "danger"} onClick={run}
            disabled={busy || !impact || (impact.needsExplicitApproval && !confirmed)}>
            {closing ? t("Bağla") : t("Aç")}
          </Button>
        </div>
      </div>
    </Dialog>
  );
}
