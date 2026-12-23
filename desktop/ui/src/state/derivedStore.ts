import type { ReadableStore } from "./createStore";

export function createDerivedStore<T>(sources: ReadableStore<unknown>[], compute: (previous: T | undefined) => T): ReadableStore<T> {
  const listeners = new Set<() => void>();
  let derived: { inputs: unknown[]; value: T } | undefined;
  let announced: T | undefined;
  let stop: (() => void)[] = [];

  const get = (): T => {
    const inputs = sources.map((source) => source.get());
    if (!derived || inputs.some((input, index) => !Object.is(input, derived?.inputs[index]))) {
      derived = { inputs, value: compute(derived?.value) };
    }

    return derived.value;
  };

  const announce = () => {
    const value = get();
    if (!Object.is(value, announced)) {
      announced = value;
      listeners.forEach((listener) => listener());
    }
  };

  return {
    get,
    subscribe: (listener) => {
      if (listeners.size === 0) {
        announced = get();
        stop = sources.map((source) => source.subscribe(announce));
      }

      listeners.add(listener);
      return () => {
        if (listeners.delete(listener) && listeners.size === 0) {
          stop.forEach((unsubscribe) => unsubscribe());
          stop = [];
        }
      };
    }
  };
}
