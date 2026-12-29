import { useEffect, useState } from "react";
import { api, messageOf, type Booking, type Bookings } from "../api";
import { formatDay, formatMoment, nightsBetween } from "../dates";
import { t } from "../i18n";
import { unitName } from "../names";
import { Notice } from "../ui";

const INCOME = [
  { key: "today", label: "Bu gün" },
  { key: "week", label: "Bu həftə" },
  { key: "month", label: "Bu ay" },
  { key: "all", label: "Cəmi" },
] as const;

const money = (amount: number) => `${amount} AZN`;

function BookingCard({ booking }: { booking: Booking }) {
  return (
    <li className="flex flex-wrap items-start justify-between gap-x-8 gap-y-3 px-4 py-4 text-sm">
      <div className="min-w-0 space-y-1">
        <p className="break-words text-base font-medium">{booking.name} <span className="text-soft">№{booking.number}</span></p>
        <a href={`tel:${booking.phone}`} className="inline-block text-forest underline underline-offset-2 tabular-nums">{booking.phone}</a>
        <p>{formatDay(booking.start)} – {formatDay(booking.end)}</p>
        <p className="text-soft">
          {[unitName(booking.unit), t("Gecə: {count}", { count: nightsBetween(booking.start, booking.end) }), t("Qonaq: {count}", { count: booking.guests })].join(" · ")}
        </p>
        <p className="text-soft">{t("Təsdiqləndi: {moment}", { moment: formatMoment(booking.confirmedAt) })}</p>
      </div>
      <dl className="grid grid-cols-[auto_auto] gap-x-4 gap-y-1 tabular-nums [&>dd]:text-right">
        <dt className="text-soft">{t("Məbləğ")}</dt><dd>{money(booking.total)}</dd>
        <dt className="text-soft">{t("Ödənilib (beh)")}</dt><dd>{money(booking.paid)}</dd>
        <dt className="text-soft">{t("Qalıq")}</dt><dd className="font-medium">{money(booking.remaining)}</dd>
      </dl>
    </li>
  );
}

function BookingList({ title, empty, bookings }: { title: string; empty: string; bookings: Booking[] }) {
  return (
    <section>
      <h2 className="mb-3 font-serif text-xl">{title}</h2>
      {bookings.length === 0
        ? <p className="text-sm text-soft">{empty}</p>
        : <ul className="divide-y divide-line rounded-xl border border-line bg-white">{bookings.map(booking => <BookingCard key={booking.number} booking={booking} />)}</ul>}
    </section>
  );
}

export function BookingsPage() {
  const [data, setData] = useState<Bookings | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    api.bookings().then(setData, reason => setError(messageOf(reason)));
  }, []);

  return (
    <div className="space-y-8">
      <div>
        <h1 className="font-serif text-2xl">{t("Rezervasiyalar")}</h1>
        <p className="mt-1 text-sm text-soft">{t("Yalnız Qubi ilə gələn və Telegram-da təsdiq etdiyiniz rezervasiyalar. Airbnb, Booking.com və VRBO burada yoxdur.")}</p>
      </div>
      {error && <Notice tone="error">{error}</Notice>}
      {!data && !error && <p className="text-soft">{t("Yüklənir…")}</p>}
      {data && (
        <>
          <section>
            <h2 className="mb-3 font-serif text-xl">{t("Gəlir")}</h2>
            <dl className="grid grid-cols-2 gap-3 sm:grid-cols-4">
              {INCOME.map(({ key, label }) => (
                <div key={key} className="rounded-xl border border-line bg-white px-4 py-3">
                  <dt className="text-sm text-soft">{t(label)}</dt>
                  <dd className="mt-1 text-xl font-medium tabular-nums">{money(data.income[key].total)}</dd>
                  <dd className="text-sm text-soft">{t("Rezervasiya: {count}", { count: data.income[key].count })}</dd>
                </div>
              ))}
            </dl>
            <p className="mt-2 text-sm text-soft">{t("Rezervasiyanın tam məbləği, təsdiq etdiyiniz günə görə: beh və qalıq birlikdə.")}</p>
          </section>
          <BookingList title={t("Gələcək və davam edən")} empty={t("Gələcək rezervasiya yoxdur.")} bookings={data.coming} />
          {data.past.length > 0 && <BookingList title={t("Bitmiş")} empty="" bookings={data.past} />}
        </>
      )}
    </div>
  );
}
