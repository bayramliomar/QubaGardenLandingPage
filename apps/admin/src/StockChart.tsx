import { useState, type PointerEvent } from "react";
import { t } from "./i18n";

export interface Point { label: string; value: number; previous: number | null }

const WIDTH = 800;
const HEIGHT = 280;
const TOP = 16;
const BOTTOM = 28;
const RIGHT = 44;

/** A round number at or above `value`, so that the grid lines are whole people. */
function niceMax(value: number): number {
  if (value <= 4) return 4;
  const power = 10 ** Math.floor(Math.log10(value));
  const step = [1, 2, 4, 5, 8, 10].find(candidate => candidate * power >= value) ?? 10;
  return Math.ceil((step * power) / 4) * 4;
}

/** Line chart in the manner of a stock chart: drag or hover to read a single point. */
export function StockChart({ points, rising }: { points: Point[]; rising: boolean }) {
  const [active, setActive] = useState<number | null>(null);
  const max = niceMax(Math.max(...points.map(point => Math.max(point.value, point.previous ?? 0))));
  const x = (index: number) => (index / (points.length - 1)) * (WIDTH - RIGHT);
  const y = (value: number) => TOP + (1 - value / max) * (HEIGHT - TOP - BOTTOM);
  const line = (valueOf: (point: Point) => number) =>
    points.map((point, index) => `${index ? "L" : "M"}${x(index).toFixed(1)} ${y(valueOf(point)).toFixed(1)}`).join("");

  const current = line(point => point.value);
  const color = rising ? "text-forest" : "text-danger";
  const labelEvery = Math.ceil(points.length / 5);
  const shown = active === null ? null : points[active];

  const track = (event: PointerEvent<SVGSVGElement>) => {
    const box = event.currentTarget.getBoundingClientRect();
    const position = ((event.clientX - box.left) / box.width) * WIDTH / (WIDTH - RIGHT);
    setActive(Math.min(points.length - 1, Math.max(0, Math.round(position * (points.length - 1)))));
  };

  return (
    <figure>
      <figcaption className="mb-2 min-h-6 text-sm tabular-nums" aria-live="polite">
        {shown ? (
          <><strong>{t("{label}: {count} nəfər", { label: shown.label, count: shown.value })}</strong>{shown.previous !== null && <span className="text-soft"> · {t("əvvəlki dövrdə {count}", { count: shown.previous })}</span>}</>
        ) : (
          <span className="text-soft">{t("Rəqəmi görmək üçün qrafikin üstünə toxunun.")}</span>
        )}
      </figcaption>
      <svg viewBox={`0 0 ${WIDTH} ${HEIGHT}`} role="img" aria-label={t("Ziyarətçilərin qrafiki")} className={`w-full touch-pan-y select-none ${color}`}
        onPointerMove={track} onPointerDown={track} onPointerLeave={() => setActive(null)}>
        {[0, 1, 2, 3, 4].map(step => {
          const value = (max / 4) * step;
          return (
            <g key={step}>
              <line x1={0} x2={WIDTH - RIGHT} y1={y(value)} y2={y(value)} className="stroke-line" />
              <text x={WIDTH - RIGHT + 8} y={y(value) + 5} className="fill-soft text-[14px]">{value}</text>
            </g>
          );
        })}
        {points.map((point, index) => index % labelEvery === 0 && index + labelEvery / 2 < points.length && (
          <text key={index} x={x(index)} y={HEIGHT - 6} className="fill-soft text-[14px]">{point.label}</text>
        ))}
        <path d={`${current}L${x(points.length - 1)} ${y(0)}L0 ${y(0)}Z`} fill="currentColor" opacity={0.1} />
        {points[0].previous !== null && (
          <path d={line(point => point.previous ?? 0)} fill="none" strokeDasharray="5 5" strokeWidth={1.5} className="stroke-soft" opacity={0.7} />
        )}
        <path d={current} fill="none" stroke="currentColor" strokeWidth={2.5} strokeLinejoin="round" />
        {active !== null && shown && (
          <>
            <line x1={x(active)} x2={x(active)} y1={TOP} y2={y(0)} strokeDasharray="3 3" className="stroke-soft" />
            <circle cx={x(active)} cy={y(shown.value)} r={5} fill="currentColor" stroke="white" strokeWidth={2} />
          </>
        )}
      </svg>
    </figure>
  );
}
