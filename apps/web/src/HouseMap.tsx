import { useState } from "react";
import { HOUSE_URL, tryAlternateImageFormat } from "@/media";

type FloorId = "floor1" | "floor2";

/** Outlines on the 1600 × 1067 picture behind `HOUSE_URL`: they fit that picture only. */
const FLOORS: { id: FloorId; outline: string; color: string; label: string }[] = [
  {
    id: "floor2", color: "var(--color-secondary)", label: "top-[25%]",
    outline: "M297 560 L302 347 L270 345 L352 0 L1165 0 L1303 228 L1252 262 L1256 548 L860 541 L515 541 Z",
  },
  {
    id: "floor1", color: "var(--color-primary)", label: "top-[66%]",
    outline: "M297 574 L515 555 L860 555 L1256 562 L1265 905 L886 1022 L700 926 L540 962 L290 832 Z",
  },
];

/** The house itself shows where each floor is; pressing a floor leads to it. */
export function HouseMap({ floors, onSelect }: {
  floors: Record<FloorId, { title: string; guests: string }>;
  onSelect: (id: FloorId) => void;
}) {
  const [active, setActive] = useState<FloorId | null>(null);
  return (
    <div className="relative mx-auto aspect-square max-w-4xl overflow-hidden rounded-2xl shadow-lg sm:aspect-[1600/1067]" data-testid="house-map">
      {/* A narrow screen shows the square with the house in it, a wide one the whole picture. */}
      <div className="absolute inset-y-0 left-0 aspect-[1600/1067] -translate-x-[15%] sm:translate-x-0">
        <img src={HOUSE_URL} alt="" loading="lazy" decoding="async" onError={tryAlternateImageFormat} className="h-full w-full object-cover" />
        <svg viewBox="0 0 1600 1067" className="absolute inset-0 h-full w-full" aria-hidden>
          {FLOORS.map(({ id, outline, color }) => (
            <path key={id} d={outline} fill={color} stroke="white" strokeWidth={5} strokeLinejoin="round"
              onClick={() => onSelect(id)} onPointerEnter={() => setActive(id)} onPointerLeave={() => setActive(null)}
              className="cursor-pointer transition-[fill-opacity] duration-300" fillOpacity={active === id ? 0.5 : 0.3} />
          ))}
        </svg>
      </div>
      {FLOORS.map(({ id, color, label }) => (
        <button key={id} type="button" data-testid={`house-map-${id}`} onClick={() => onSelect(id)}
          onPointerEnter={() => setActive(id)} onPointerLeave={() => setActive(null)}
          className={`absolute left-1/2 -translate-x-1/2 -translate-y-1/2 whitespace-nowrap rounded-2xl px-5 py-2.5 text-center text-white shadow-lg sm:left-[48%] sm:px-7 sm:py-3.5 ${label}`}
          style={{ backgroundColor: color }}>
          <span className="block font-serif text-2xl leading-tight lining-nums sm:text-4xl">{floors[id].title}</span>
          <span className="block text-sm">{floors[id].guests}</span>
        </button>
      ))}
    </div>
  );
}
