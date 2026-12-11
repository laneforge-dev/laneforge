import { useEffect, useRef } from "react";

export function useCockpitKeys(keys: string[], focusCard: (key: string) => void) {
  const lastFocused = useRef(-1);
  const latest = useRef({ keys, focusCard });
  latest.current = { keys, focusCard };

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      const { keys: current, focusCard: focus } = latest.current;
      if ((event.metaKey || event.ctrlKey) && !event.shiftKey && !event.altKey && /^[1-9]$/.test(event.key)) {
        const key = current[Number(event.key) - 1];
        if (key) {
          event.preventDefault();
          focus(key);
        }
        return;
      }

      const target = event.target instanceof Element ? event.target : null;
      if (target?.closest("input, textarea, select, [contenteditable]") || event.metaKey || event.ctrlKey || event.altKey) {
        return;
      }

      const key = event.key.toLowerCase();
      if ((key !== "j" && key !== "k") || current.length === 0) {
        return;
      }

      event.preventDefault();
      const step = key === "j" ? 1 : -1;
      const next =
        lastFocused.current < 0
          ? step > 0
            ? 0
            : current.length - 1
          : (lastFocused.current + step + current.length) % current.length;
      lastFocused.current = next;
      focus(current[next]);
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, []);

  return {
    setLastFocused: (index: number) => {
      lastFocused.current = index;
    }
  };
}
