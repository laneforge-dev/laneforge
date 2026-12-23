import { describe, expect, it } from "vitest";
import { ApiError } from "../../api/apiError";
import { problemMessage } from "./errorMessages";

describe("problemMessage", () => {
  it("should_use_the_api_error_text_for_an_api_error", () => {
    const error = new ApiError(502, "Failed", "host said no", null, {});
    expect(problemMessage(error, "fallback")).toBe("host said no");
  });

  it("should_show_a_generic_text_for_a_plain_error", () => {
    expect(problemMessage(new Error("TypeError: x is undefined"), "fallback")).toBe("Something went wrong. Try again.");
  });

  it("should_use_the_fallback_for_a_non_error_value", () => {
    expect(problemMessage("boom", "fallback")).toBe("fallback");
  });
});
