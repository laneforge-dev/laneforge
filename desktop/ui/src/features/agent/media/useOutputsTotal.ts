import { useEffect, useState } from "react";
import { outputMediaSources } from "../../../api/types/media";
import { requireClient } from "../../../state/stores";
import { subscribeMediaUpdates } from "./mediaUpdates";

export function useOutputsTotal(sessionId: string): number | null {
  const [total, setTotal] = useState<number | null>(null);

  useEffect(() => {
    let active = true;
    let timer: number | undefined;
    const load = () => {
      try {
        requireClient()
          .getAgentMedia(sessionId, { sources: outputMediaSources, limit: 1 })
          .then(
            (page) => active && setTotal(page.total),
            () => undefined
          );
      } catch {
        return;
      }
    };
    setTotal(null);
    load();
    const unsubscribe = subscribeMediaUpdates((media) => {
      if (media.sessionId === sessionId && media.sources.some((source) => outputMediaSources.includes(source))) {
        window.clearTimeout(timer);
        timer = window.setTimeout(load, 200);
      }
    });
    return () => {
      active = false;
      window.clearTimeout(timer);
      unsubscribe();
    };
  }, [sessionId]);

  return total;
}
