/** The assistant's face: our house, with windows for eyes. The eyes blink. */
export function ChatFace({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 48 48" className={className} aria-hidden>
      <path d="M33 8h4v9h-4z" fill="#8a5a3c" />
      <path d="M10 21h28v20a2 2 0 0 1-2 2H12a2 2 0 0 1-2-2z" fill="#fbf8f1" />
      <path d="M24 9 10.5 22v3h27v-3z" fill="#fbf8f1" />
      <path d="M24 4 5 22.5l2.8 2.9L24 9.8l16.2 15.6 2.8-2.9z" fill="#8a5a3c" />
      <g className="chat-eyes">
        <rect x="14.5" y="22.5" width="7" height="8.5" rx="1.3" fill="#33291f" />
        <rect x="26.5" y="22.5" width="7" height="8.5" rx="1.3" fill="#33291f" />
        <path d="M16 24h2v2.5h-2zM28 24h2v2.5h-2z" fill="#ffd98a" />
      </g>
      <path d="M17.5 35c1.6 3.2 4 4.5 6.5 4.5s4.9-1.3 6.5-4.5" fill="none" stroke="#33291f" strokeWidth="2.2" strokeLinecap="round" />
    </svg>
  );
}
