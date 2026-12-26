import { useRef, useState } from "react";

/** Classes of the row and of each thing in it. The browser itself moves the row under the finger and stops it at a whole picture. */
export const SWIPE_ROW = "flex overflow-x-auto overscroll-x-contain snap-x snap-mandatory [scrollbar-width:none] [&::-webkit-scrollbar]:hidden";
export const SWIPE_ITEM = "w-full shrink-0 snap-center snap-always";

/** A row of `count` things, one wide, moved by the finger or by `show`. `onMove` is called for both. */
export function useSwipeRow(count: number, onMove: () => void) {
  const row = useRef<HTMLDivElement>(null);
  const [index, setIndex] = useState(0);
  /** Where the row is going, so that quick presses add up. */
  const target = useRef(0);

  // Not `clientWidth`: that is rounded, and over many pictures the error adds up.
  const widthOf = (element: HTMLDivElement) => element.scrollWidth / count;

  const show = (wanted: number, isInstant = false) => {
    const element = row.current;
    if (!element) return;
    const next = (wanted + count) % count;
    // From the last to the first the pictures between would rush past.
    const jumps = isInstant || Math.abs(next - target.current) > 1 || matchMedia("(prefers-reduced-motion: reduce)").matches;
    target.current = next;
    // In Arabic the row starts on the right and scrolls to negative values.
    const side = getComputedStyle(element).direction === "rtl" ? -1 : 1;
    element.scrollTo({ left: side * next * widthOf(element), behavior: jumps ? "instant" : "smooth" });
  };

  const onScroll = () => {
    const width = widthOf(row.current!);
    if (width === 0) return;
    const place = Math.abs(row.current!.scrollLeft) / width, nearest = Math.min(Math.round(place), count - 1);
    if (Math.abs(place - nearest) < 0.02) target.current = nearest;
    if (nearest === index) return;
    setIndex(nearest);
    onMove();
  };

  return { row, index, onScroll, show, step: (by: number) => show(target.current + by) };
}
