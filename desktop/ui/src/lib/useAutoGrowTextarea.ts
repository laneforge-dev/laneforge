import { useLayoutEffect, useRef } from "react";

const maxTextareaHeight = 240;

export function useAutoGrowTextarea(value: string) {
  const ref = useRef<HTMLTextAreaElement>(null);

  useLayoutEffect(() => {
    const element = ref.current;
    if (element) {
      element.style.height = "auto";
      element.style.height = `${Math.min(element.scrollHeight, maxTextareaHeight)}px`;
    }
  }, [value]);

  return ref;
}
