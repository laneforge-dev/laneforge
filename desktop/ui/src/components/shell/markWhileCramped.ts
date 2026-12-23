const smallestReadableWidth = 48;

export function markWhileCramped(element: HTMLElement | null): () => void {
  if (!element || typeof ResizeObserver === "undefined") {
    return () => undefined;
  }

  const observer = new ResizeObserver(() => {
    element.toggleAttribute("data-cramped", element.clientWidth < smallestReadableWidth && element.scrollWidth > element.clientWidth);
  });
  observer.observe(element);
  return () => observer.disconnect();
}
