import { useEffect, useState, type RefObject } from "react";
import type { MediaImageState } from "./MediaImageState";
import { loadMediaImageUrl } from "./mediaImageUrl";

export function useMediaImage(sessionId: string, mediaId: string, target: RefObject<Element | null>): MediaImageState {
  const [state, setState] = useState<MediaImageState>({ src: null, failed: false });

  useEffect(() => {
    let active = true;
    const load = () =>
      loadMediaImageUrl(sessionId, mediaId).then(
        (src) => active && setState({ src, failed: false }),
        () => active && setState({ src: null, failed: true })
      );
    setState({ src: null, failed: false });

    const element = target.current;
    if (!element || typeof IntersectionObserver === "undefined") {
      void load();
      return () => {
        active = false;
      };
    }

    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          observer.disconnect();
          void load();
        }
      },
      { rootMargin: "200px" }
    );
    observer.observe(element);
    return () => {
      active = false;
      observer.disconnect();
    };
  }, [sessionId, mediaId, target]);

  return state;
}
