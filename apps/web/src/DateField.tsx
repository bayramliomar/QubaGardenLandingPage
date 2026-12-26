import { useEffect, useRef, useState } from "react";
import { CalendarDays, ChevronLeft, ChevronRight } from "lucide-react";
import { buildMonthCells, formatDateKey, parseDateKey, shiftMonth, startOfMonth } from "@/calendarDates";
import { dateText, maskDateText, parseDateText } from "@/dateText";

interface CalendarWords { months: readonly string[]; weekdays: readonly string[]; previous: string; next: string }

/** A date that is typed, or picked from a small calendar where taken days cannot be pressed. */
export function DateField({ label, value, min, max, placeholder, testId, opensAt, alignEnd = false, calendar, canPick, onChange, onPick }: {
  label: string; value: string; min: string; max: string; placeholder: string; testId: string;
  opensAt: string; alignEnd?: boolean; calendar: CalendarWords; canPick: (day: Date) => boolean;
  onChange: (key: string) => void; onPick: (key: string) => void;
}) {
  const [draft, setDraft] = useState(dateText(value));
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  useEffect(() => setDraft(dateText(value)), [value]);

  useEffect(() => {
    if (!open) return;
    const outside = (event: PointerEvent) => { if (!box.current?.contains(event.target as Node)) setOpen(false); };
    const escape = (event: KeyboardEvent) => { if (event.key === "Escape") setOpen(false); };
    document.addEventListener("pointerdown", outside);
    document.addEventListener("keydown", escape);
    return () => { document.removeEventListener("pointerdown", outside); document.removeEventListener("keydown", escape); };
  }, [open]);

  const change = (typed: string) => {
    const text = maskDateText(typed);
    setDraft(text);
    const key = text === "" ? "" : parseDateText(text);
    // Only a senseless year is held back here; a past or taken day gets the page's own message.
    if (key === "" || (key !== null && key.slice(0, 4) >= min.slice(0, 4) && key <= max)) onChange(key);
  };

  return (
    <div ref={box} className="relative min-w-0">
      <div className="rounded-2xl bg-background px-3 py-3 focus-within:ring-2 focus-within:ring-primary sm:px-4">
        <div className="flex items-center justify-between gap-1">
          <label htmlFor={testId} className="min-w-0 text-xs text-muted-foreground">{label}</label>
          <button type="button" data-action="dates" onClick={() => setOpen(value => !value)} aria-label={label} aria-expanded={open} data-testid={`${testId}-open`}
            className="-m-2 shrink-0 p-2 text-primary/70 transition-colors hover:text-primary focus:outline-none">
            <CalendarDays className="h-4 w-4" strokeWidth={1.5} aria-hidden />
          </button>
        </div>
        <input id={testId} type="text" inputMode="numeric" autoComplete="off" value={draft} placeholder={placeholder} data-testid={testId} data-action="dates"
          onChange={event => change(event.target.value)} onBlur={() => setDraft(dateText(value))}
          // With a mouse the whole field opens the calendar; on a phone the keyboard would cover it, so there only the icon does.
          onClick={() => { if (window.matchMedia("(pointer: fine)").matches) setOpen(true); }}
          className="mt-1 block w-full min-w-0 bg-transparent text-sm font-medium text-foreground placeholder:text-xs placeholder:font-normal sm:placeholder:text-sm placeholder:text-muted-foreground/70 focus:outline-none" />
      </div>
      {open && (
        <MonthPopup key={opensAt} value={value} min={min} max={max} opensAt={opensAt} alignEnd={alignEnd} words={calendar} canPick={canPick}
          onPick={key => { onPick(key); setOpen(false); }} />
      )}
    </div>
  );
}

function MonthPopup({ value, min, max, opensAt, alignEnd, words, canPick, onPick }: {
  value: string; min: string; max: string; opensAt: string; alignEnd: boolean; words: CalendarWords;
  canPick: (day: Date) => boolean; onPick: (key: string) => void;
}) {
  const [month, setMonth] = useState(() => startOfMonth(parseDateKey(opensAt)));
  const monthKey = formatDateKey(month).slice(0, 7);
  const arrow = "flex h-9 w-9 items-center justify-center rounded-full text-foreground transition-colors hover:bg-accent disabled:invisible";
  return (
    <div data-testid="date-popup" className={`absolute top-full z-30 mt-2 w-[min(18rem,calc(100vw-4.5rem))] rounded-2xl bg-card p-3 shadow-[0_8px_40px_rgb(0_0_0/0.14)] ${alignEnd ? "end-0" : "start-0"}`}>
      <div className="mb-2 flex items-center justify-between">
        <button type="button" className={arrow} aria-label={words.previous} disabled={monthKey <= min.slice(0, 7)} onClick={() => setMonth(shiftMonth(month, -1))}><ChevronLeft className="h-4 w-4 rtl:-scale-x-100" /></button>
        <p className="text-sm font-medium">{words.months[month.getMonth()]} {month.getFullYear()}</p>
        <button type="button" className={arrow} aria-label={words.next} disabled={monthKey >= max.slice(0, 7)} onClick={() => setMonth(shiftMonth(month, 1))}><ChevronRight className="h-4 w-4 rtl:-scale-x-100" /></button>
      </div>
      <div className="grid grid-cols-7 gap-0.5 text-center">
        {words.weekdays.map(day => <span key={day} className="pb-1 text-[10px] text-muted-foreground">{day}</span>)}
        {buildMonthCells(month).map((day, index) => {
          if (!day) return <span key={`empty-${index}`} />;
          const key = formatDateKey(day);
          return (
            <button key={key} type="button" data-action="dates" disabled={!canPick(day)} onClick={() => onPick(key)} aria-label={dateText(key)}
              className={`h-9 rounded-lg text-sm transition-colors disabled:cursor-not-allowed disabled:bg-transparent disabled:text-muted-foreground/40 disabled:line-through ${key === value ? "bg-green-600 text-white" : "text-foreground hover:bg-green-100"}`}>
              {day.getDate()}
            </button>
          );
        })}
      </div>
    </div>
  );
}
