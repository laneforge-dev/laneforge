import { useEffect, useState } from "react";

const tick = 30_000;

export function useClock(wakeAt: number | null = null): number {
  const [now, setNow] = useState(() => Date.now());

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), tick);
    return () => window.clearInterval(timer);
  }, []);

  useEffect(() => {
    if (wakeAt === null) {
      return;
    }

    const timer = window.setTimeout(() => setNow(Date.now()), Math.max(0, wakeAt - Date.now()));
    return () => window.clearTimeout(timer);
  }, [wakeAt]);

  return now;
}
