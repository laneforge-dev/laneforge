export interface CommitSample {
  at: number;
  duration: number;
}

export interface ComponentSample {
  name: string;
  renders: number;
  selfMs: number;
}

export interface FrameSample {
  frames: number[];
  longTasks: number[];
}

export interface InputSample {
  name: string;
  duration: number;
  processing: number;
}

export interface BenchProbe {
  commits: CommitSample[];
  trackComponents: boolean;
  components: Record<string, { renders: number; selfMs: number }>;
  markers: Record<string, number>;
  watchMarkers: string[];
  inputs: InputSample[];
  longTasks: number[];
  reset(): void;
}

declare global {
  interface Window {
    __bench: BenchProbe;
  }
}

export function installProbes(): void {
  interface Fiber {
    tag: number;
    type: unknown;
    flags: number;
    actualDuration?: number;
    alternate: Fiber | null;
    child: Fiber | null;
    sibling: Fiber | null;
  }

  const probe: BenchProbe = {
    commits: [],
    trackComponents: false,
    components: {},
    markers: {},
    watchMarkers: [],
    inputs: [],
    longTasks: [],
    reset() {
      probe.commits = [];
      probe.components = {};
      probe.markers = {};
      probe.watchMarkers = [];
      probe.inputs = [];
      probe.longTasks = [];
    }
  };
  window.__bench = probe;

  const nameOf = (type: unknown): string | null => {
    if (typeof type === "function") {
      const candidate = type as { displayName?: string; name?: string };
      return candidate.displayName || candidate.name || "Anonymous";
    }
    if (type && typeof type === "object") {
      const wrapped = type as { displayName?: string; type?: unknown; render?: unknown };
      return wrapped.displayName || nameOf(wrapped.type) || nameOf(wrapped.render);
    }
    return null;
  };

  const performedWork = 1;
  const visit = (fiber: Fiber | null) => {
    const stack: Fiber[] = fiber ? [fiber] : [];
    while (stack.length > 0) {
      const current = stack.pop() as Fiber;
      const name = (current.flags & performedWork) !== 0 ? nameOf(current.type) : null;
      if (name) {
        let childTotal = 0;
        for (let child = current.child; child; child = child.sibling) {
          childTotal += child.actualDuration ?? 0;
        }
        const entry = probe.components[name] ?? { renders: 0, selfMs: 0 };
        entry.renders += 1;
        entry.selfMs += Math.max(0, (current.actualDuration ?? 0) - childTotal);
        probe.components[name] = entry;
      }
      if (current.sibling) stack.push(current.sibling);
      const skipped = current.alternate !== null && current.alternate.child === current.child;
      if (current.child && !skipped) stack.push(current.child);
    }
  };

  const hook = {
    supportsFiber: true,
    renderers: new Map(),
    isDisabled: false,
    checkDCE() {},
    inject() {
      return 1;
    },
    onScheduleFiberRoot() {},
    onCommitFiberUnmount() {},
    onPostCommitFiberRoot() {},
    onCommitFiberRoot(_id: number, root: { current: Fiber }) {
      probe.commits.push({ at: performance.now(), duration: root.current.actualDuration ?? 0 });
      if (probe.trackComponents) {
        visit(root.current.child);
      }
    }
  };
  Object.defineProperty(window, "__REACT_DEVTOOLS_GLOBAL_HOOK__", { value: hook, configurable: true });

  new PerformanceObserver((list) => {
    for (const entry of list.getEntries()) {
      probe.longTasks.push(entry.duration);
    }
  }).observe({ type: "longtask", buffered: true });

  new PerformanceObserver((list) => {
    for (const entry of list.getEntries() as PerformanceEventTiming[]) {
      probe.inputs.push({ name: entry.name, duration: entry.duration, processing: entry.processingEnd - entry.processingStart });
    }
  }).observe({ type: "event", durationThreshold: 0, buffered: true } as PerformanceObserverInit);

  const markerObserver = new MutationObserver((mutations) => {
    if (probe.watchMarkers.length === 0) return;
    const found: string[] = [];
    for (const mutation of mutations) {
      for (const node of mutation.addedNodes) {
        const text = node.textContent ?? "";
        for (const marker of probe.watchMarkers) {
          if (text.includes(marker)) found.push(marker);
        }
      }
    }
    if (found.length === 0) return;
    probe.watchMarkers = probe.watchMarkers.filter((marker) => !found.includes(marker));
    requestAnimationFrame(() => {
      const now = Date.now();
      found.forEach((marker) => {
        probe.markers[marker] = now;
      });
    });
  });
  const observeBody = () => markerObserver.observe(document.body, { childList: true, subtree: true });
  if (document.body) observeBody();
  else document.addEventListener("DOMContentLoaded", observeBody, { once: true });
}
