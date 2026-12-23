import { useState } from "react";

export const revealClass = "animate-fade-in";

export function useRevealAfterLoading(loading: boolean): string | undefined {
  const [sawLoading, setSawLoading] = useState(loading);
  if (loading && !sawLoading) {
    setSawLoading(true);
  }
  return !loading && sawLoading ? revealClass : undefined;
}
