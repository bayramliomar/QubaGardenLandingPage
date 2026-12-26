/** The left edges of the two windows. */
const WINDOWS = [13.5, 27];

/**
 * Qubi's face: our house, with windows for eyes and the door under them. The blinds blink and the door opens now and then.
 * With `canWave` a hand comes out from behind the wall and greets the guest, over and over.
 */
export function ChatFace({ className = "", canWave = false }: { className?: string; canWave?: boolean }) {
  return (
    <svg viewBox="0 0 48 48" className={`overflow-visible ${className}`} aria-hidden>
      {canWave && (
        <g className="qubi-arm">
          <path d="M12 36C6 37 2 33 0 28" fill="none" stroke="#fbf8f1" strokeWidth="3.4" strokeLinecap="round" />
          <circle cx="-0.8" cy="25" r="4" fill="#fbf8f1" />
          <path d="M1 26 4.4 23.6" stroke="#fbf8f1" strokeWidth="2.2" strokeLinecap="round" />
        </g>
      )}
      <path d="M33 8h4v9h-4z" fill="#8a5a3c" />
      <path d="M10 21h28v20a2 2 0 0 1-2 2H12a2 2 0 0 1-2-2z" fill="#fbf8f1" />
      <path d="M24 9 10.5 22v3h27v-3z" fill="#fbf8f1" />
      <path d="M24 4 5 22.5l2.8 2.9L24 9.8l16.2 15.6 2.8-2.9z" fill="#7a4522" />
      {WINDOWS.map((x) => (
        <g key={x}>
          <rect x={x} y="21.5" width="7.5" height="8" rx="1" fill="#33291f" />
          <path d={`M${x + 1.5} 24h2v2.5h-2z`} fill="#ffd98a" />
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
