import { lazy, useState, type ReactNode } from "react";

type Page<Props> = (props: Props) => ReactNode;

interface PreloadableComponent<Props> {
  (props: Props): ReactNode;
  preload(): Promise<Page<Props>>;
}

export function preloadableLazy<Props extends object>(load: () => Promise<Page<Props>>): PreloadableComponent<Props> {
  let loaded: Page<Props> | null = null;
  let pending: Promise<Page<Props>> | null = null;

  const preload = () => {
    pending ??= load().then(
      (component) => (loaded = component),
      (error: unknown) => {
        pending = null;
        throw error;
      }
    );
    return pending;
  };

  const Lazy = lazy(async () => ({ default: await preload() }));

  function Preloadable(props: Props) {
    const [Ready] = useState(() => loaded);
    return Ready ? <Ready {...props} /> : <Lazy {...props} />;
  }

  return Object.assign(Preloadable, { preload });
}

export function whenIdle(callback: () => void, fallbackDelayMs = 200): () => void {
  if (typeof window.requestIdleCallback === "function") {
    const handle = window.requestIdleCallback(callback, { timeout: 2_000 });
    return () => window.cancelIdleCallback(handle);
  }

  const timer = window.setTimeout(callback, fallbackDelayMs);
  return () => window.clearTimeout(timer);
}
