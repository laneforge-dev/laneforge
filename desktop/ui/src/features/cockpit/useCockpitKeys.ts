import { useEffect, useRef } from "react";
import type { AgentSession } from "../../api/types/agents";

export function useCockpitKeys(sessions: AgentSession[], focusSession: (id: string) => void) {
  const lastFocused = useRef(-1);
  const latest = useRef({ sessions, focusSession });
  latest.current = { sessions, focusSession };

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      const { sessions: current, focusSession: focus } = latest.current;
      if ((event.metaKey || event.ctrlKey) && !event.shiftKey && !event.altKey && /^[1-9]$/.test(event.key)) {
        const session = current[Number(event.key) - 1];
        if (session) {
          event.preventDefault();
          focus(session.id);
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
      focus(current[next].id);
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
