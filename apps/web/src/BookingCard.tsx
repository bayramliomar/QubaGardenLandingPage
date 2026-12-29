import { useEffect, useState, type FormEvent } from "react";
import { book, bookingTexts, clock, MAX_GUESTS, readBooking, sayPaid, type Booking, type BookingFailure, type Unit } from "@/booking";
import type { Stay } from "@/chat";
import type { Language } from "@/i18n";

const ASK_EVERY_MS = 15_000;
const FIELD = "mt-1 block min-h-11 w-full rounded-xl border border-border bg-background px-3 text-base";
const BUTTON = "min-h-11 w-full rounded-xl bg-primary px-4 font-medium text-primary-foreground disabled:opacity-40";

/** Under the days in the chat: the form, then the deposit. What is written here goes to the host, not to the assistant. */
export function BookingCard({ stay, conversation, lang, names }: { stay: Stay; conversation: string; lang: Language; names: Record<Unit, string> }) {
  const t = bookingTexts[lang];
  const prices = stay.prices ?? {};
  const units = (Object.keys(MAX_GUESTS) as Unit[]).filter(unit => prices[unit] !== undefined);
  const [isOpen, setIsOpen] = useState(false);
  // Nothing is chosen in advance when there is a choice: the wrong floor would be easy to miss.
  const [unit, setUnit] = useState<Unit | "">(units.length === 1 ? units[0] : "");
  const [isSending, setIsSending] = useState(false);
  const [failure, setFailure] = useState<BookingFailure | null>(null);
  const [booking, setBooking] = useState<Booking | null>(null);

  if (units.length === 0) return null;
  if (booking) return <Deposit booking={booking} onChange={setBooking} lang={lang} />;
  if (!isOpen) return <button type="button" onClick={() => setIsOpen(true)} data-testid="button-book" className={`mt-3 ${BUTTON}`}>{t.book}</button>;

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!unit) return;
    const form = new FormData(event.currentTarget);
    setIsSending(true);
    setFailure(null);
    const result = await book({
      conversation, checkIn: stay.checkIn, checkOut: stay.checkOut, unit, guests: Number(form.get("guests")),
      name: String(form.get("name")), phone: String(form.get("phone")), total: prices[unit]!,
    });
    setIsSending(false);
    if (typeof result === "string") setFailure(result);
    else setBooking(result);
  };

  return (
    <form onSubmit={event => void submit(event)} className="mt-3 space-y-3 border-t border-border pt-3" data-testid="form-book">
      <label className="block">{t.unit}
        <select value={unit} required onChange={event => setUnit(event.target.value as Unit)} className={FIELD}>
          {!unit && <option value="" disabled />}
          {units.map(item => <option key={item} value={item}>{names[item]}</option>)}
        </select>
      </label>
      <label className="block">{t.guests}<input name="guests" type="number" inputMode="numeric" min={1} max={MAX_GUESTS[unit || "wholeHouse"]} required className={FIELD} /></label>
      <label className="block">{t.name}<input name="name" autoComplete="name" minLength={2} maxLength={60} required className={FIELD} /></label>
      <label className="block">{t.phone}<input name="phone" type="tel" autoComplete="tel" dir="ltr" maxLength={24} required className={FIELD} /></label>
      {unit && <p className="flex justify-between font-medium tabular-nums"><span>{t.total}</span><span dir="ltr">{prices[unit]} AZN</span></p>}
      {failure && <p role="alert" className="text-destructive">{t[failure]}</p>}
      <button disabled={isSending} className={BUTTON}>{t.submit}</button>
      <p className="text-xs text-muted-foreground">{t.use}</p>
    </form>
  );
}

function Deposit({ booking, onChange, lang }: { booking: Booking; onChange: (booking: Booking) => void; lang: Language }) {
  const t = bookingTexts[lang];
  const [seconds, setSeconds] = useState(booking.secondsLeft);
  const [failure, setFailure] = useState<BookingFailure | null>(null);
  const { id, status } = booking;

  useEffect(() => {
    setSeconds(booking.secondsLeft);
    if (status !== "waiting") return;
    const end = Date.now() + booking.secondsLeft * 1000;
    const timer = setInterval(() => setSeconds(Math.max(0, Math.round((end - Date.now()) / 1000))), 1000);
    return () => clearInterval(timer);
  }, [booking, status]);

  // A late deposit can still be confirmed, so an expired request is asked about too.
  useEffect(() => {
    if (status === "confirmed") return;
    const timer = setInterval(() => void readBooking(id).then(next => { if (typeof next !== "string") onChange(next); }), ASK_EVERY_MS);
    return () => clearInterval(timer);
  }, [id, status, onChange]);

  const tell = async () => {
    setFailure(null);
    const next = await sayPaid(id);
    if (typeof next === "string") setFailure(next);
    else onChange(next);
  };

  return (
    <div className="mt-3 space-y-2 border-t border-border pt-3" data-testid="booking-state" role="status">
      <p className="flex justify-between"><span>{t.number}</span><span className="font-medium tabular-nums">{booking.number}</span></p>
      <p className="flex justify-between"><span>{t.total}</span><span dir="ltr" className="tabular-nums">{booking.total} AZN</span></p>
      {status === "waiting" && <>
        <p className="flex justify-between"><span>{t.deposit}</span><span dir="ltr" className="font-medium tabular-nums">{booking.deposit} AZN</span></p>
        <p className="flex flex-wrap justify-between gap-x-3"><span>{t.account}</span><span dir="ltr" className="select-all font-medium tabular-nums">{booking.account}</span></p>
        <p>{t.hold} <span dir="ltr" aria-live="off" className="font-medium tabular-nums">{clock(seconds)}</span></p>
        {booking.saidPaid ? <p className="font-medium">{t.told}</p> : <button type="button" onClick={() => void tell()} data-testid="button-paid" className={BUTTON}>{t.paid}</button>}
        {failure && <p role="alert" className="text-destructive">{t.failed}</p>}
      </>}
      {status !== "waiting" && <p className="font-medium">{t[status]}</p>}
    </div>
  );
}
