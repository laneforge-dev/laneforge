import { renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { useRetainedValue } from "./useRetainedValue";

describe("useRetainedValue", () => {
  it("cleared_value_should_keep_returning_the_last_value_until_a_new_one_arrives", () => {
    const { result, rerender } = renderHook(({ value }: { value: string | null }) => useRetainedValue(value), {
      initialProps: { value: "lf/login" as string | null }
    });

    rerender({ value: null });
    expect(result.current).toBe("lf/login");

    rerender({ value: "lf/oauth" });
    expect(result.current).toBe("lf/oauth");
  });

  it("value_that_was_never_set_should_stay_null", () => {
    const { result } = renderHook(() => useRetainedValue<string>(null));

    expect(result.current).toBeNull();
  });
});
