import { useEffect, useState } from "react";

export const settleMs = 700;

export function useSettled(key: string): boolean {
  const [settledFor, setSettledFor] = useState<string | null>(null);

  useEffect(() => {
    const timer = window.setTimeout(() => setSettledFor(key), settleMs);
    return () => window.clearTimeout(timer);
  }, [key]);

  return settledFor === key;
}
