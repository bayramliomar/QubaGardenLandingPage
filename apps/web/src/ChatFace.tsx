import type { CSSProperties } from "react";

/** Where the sparks fly from the two corners of the house. */
const SPARKS = [[-20, -4], [-17, -15], [-9, -23], [20, -4], [17, -15], [9, -23]] as const;
/** The left edges of the two windows. */
const WINDOWS = [13.5, 27];

/**
 * Qubi's face: our house, with windows for eyes and the door under them. The blinds blink and the door opens now and then.
 * With `isGreeting` the lights go on, the door opens, the chimney smokes and the house hops, with sparks flying from under it.
 * With `isFalling` (inside `.qubi-fall`) it squashes on the ground, squeezes its eyes shut, shakes itself and lets out a puff of smoke in relief.
 */
export function ChatFace({ className = "", isGreeting = false, isFalling = false }: { className?: string; isGreeting?: boolean; isFalling?: boolean }) {
  return (
    <svg viewBox="0 0 48 48" className={`overflow-visible ${isGreeting ? "qubi-greeting" : ""} ${isFalling ? "qubi-landing" : ""} ${className}`} aria-hidden>
      {(isFalling || isGreeting) && [0, 1, 2].map((puff) => (
        <circle key={puff} className="qubi-smoke" cx="35" cy="5" r={2 + puff * 0.7} fill={isGreeting ? "#e9e4da" : "#b9b2a6"} style={{ animationDelay: `${0.4 + puff * (isGreeting ? 0.6 : 0.22)}s` }} />
      ))}
      {isGreeting && SPARKS.map(([x, y], index) => (
        <circle key={index} className="qubi-spark" cx={x < 0 ? 10 : 38} cy="42" r={index % 2 ? 1.5 : 2.1} fill={index % 2 ? "#fbf8f1" : "#ffd98a"}
          style={{ "--x": `${x}px`, "--y": `${y}px` } as CSSProperties} />
      ))}
      <path d="M33 8h4v9h-4z" fill="#8a5a3c" />
      <path d="M10 21h28v20a2 2 0 0 1-2 2H12a2 2 0 0 1-2-2z" fill="#fbf8f1" stroke="#a08a6c" strokeWidth="0.9" />
      <path d="M24 9 10.5 22v3h27v-3z" fill="#fbf8f1" />
      <path d="M24 4 5 22.5l2.8 2.9L24 9.8l16.2 15.6 2.8-2.9z" fill="#7a4522" />
      {WINDOWS.map((x) => (
        <g key={x}>
          <rect x={x} y="21.5" width="7.5" height="8" rx="1" fill="#33291f" />
          <path d={`M${x + 1.5} 24h2v2.5h-2z`} fill="#ffd98a" />
          <rect className="qubi-light" x={x + 0.8} y="22.3" width="5.9" height="6.4" rx="0.6" fill="#ffd98a" />
          <g className="qubi-blind">
            <rect x={x} y="21.5" width="7.5" height="8" rx="1" fill="#d9c7a8" />
            <path d={`M${x} 23.5h7.5M${x} 25.5h7.5M${x} 27.5h7.5`} stroke="#8a6f4d" strokeWidth="0.7" />
          </g>
        </g>
      ))}
      <path d="M20 43v-6.5a4 4 0 0 1 8 0V43z" fill="#ffd98a" />
      <g className="qubi-door">
        <path d="M20 43v-6.5a4 4 0 0 1 8 0V43z" fill="#8a5a3c" />
        <circle cx="26" cy="38.8" r="0.9" fill="#ffd98a" />
      </g>
    </svg>
  );
}
