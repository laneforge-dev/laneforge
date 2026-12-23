import { useEffect, useRef, type RefObject } from "react";

export function useFocusAfterAttach(input: RefObject<HTMLTextAreaElement | null>, sessionId: string, count: number): void {
  const seen = useRef({ sessionId, count });

  useEffect(() => {
    const added = seen.current.sessionId === sessionId && count > seen.current.count;
    seen.current = { sessionId, count };
    if (added) {
      input.current?.focus();
    }
  }, [input, sessionId, count]);
}
