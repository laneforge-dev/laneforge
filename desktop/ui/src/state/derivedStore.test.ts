import { describe, expect, it, vi } from "vitest";
import { createStore } from "./createStore";
import { createDerivedStore } from "./derivedStore";

describe("createDerivedStore", () => {
  it("computes_once_per_source_change", () => {
    const source = createStore(1);
    const compute = vi.fn(() => source.get() * 2);
    const derived = createDerivedStore([source], compute);

    expect(derived.get()).toBe(2);
    expect(derived.get()).toBe(2);
    source.set(4);

    expect(derived.get()).toBe(8);
    expect(compute).toHaveBeenCalledTimes(2);
  });

  it("notifies_once_and_only_when_the_value_changed", () => {
    const source = createStore(1);
    const parity = createDerivedStore([source], () => source.get() % 2);
    const both = createDerivedStore([source, parity], () => `${parity.get()}`);
    const listener = vi.fn();
    const unsubscribe = both.subscribe(listener);

    source.set(3);
    expect(listener).not.toHaveBeenCalled();
    source.set(4);
    expect(listener).toHaveBeenCalledTimes(1);

    unsubscribe();
    source.set(5);
    expect(listener).toHaveBeenCalledTimes(1);
    expect(both.get()).toBe("1");
  });
});
