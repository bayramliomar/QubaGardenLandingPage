import { useEffect, useState } from "react";
import { dateText, maskDateText, parseDateText } from "@/dateText";

/** A date typed by hand. The calendar follows as soon as the date is complete; an unfinished one goes back on leaving. */
export function DateField({ label, value, min, max, placeholder, testId, onChange }: {
  label: string; value: string; min: string; max: string; placeholder: string; testId: string; onChange: (key: string) => void;
}) {
  const [draft, setDraft] = useState(dateText(value));
  useEffect(() => setDraft(dateText(value)), [value]);
  const change = (typed: string) => {
    const text = maskDateText(typed);
    setDraft(text);
    const key = text === "" ? "" : parseDateText(text);
    // Only a senseless year is held back here; a past or taken day gets the page's own message.
    if (key === "" || (key !== null && key.slice(0, 4) >= min.slice(0, 4) && key <= max)) onChange(key);
  };
  return (
    <label className="block min-w-0 rounded-2xl bg-background px-4 py-3 focus-within:ring-2 focus-within:ring-primary">
      <span className="block text-xs text-muted-foreground">{label}</span>
      <input type="text" inputMode="numeric" autoComplete="off" value={draft} placeholder={placeholder} data-testid={testId} data-action="dates"
        onChange={event => change(event.target.value)} onBlur={() => setDraft(dateText(value))}
        className="mt-1 block w-full min-w-0 bg-transparent text-sm font-medium text-foreground placeholder:text-xs placeholder:font-normal sm:placeholder:text-sm placeholder:text-muted-foreground/70 focus:outline-none" />
    </label>
  );
}
