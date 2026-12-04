import { describe, expect, it } from "vitest";
import { isValidLaneName, suggestLaneName } from "./laneName";

describe("laneName", () => {
  it.each(["fix-login", "a", "123", "x".repeat(64)])("isValidLaneName_should_accept_%s", (name) => {
    expect(isValidLaneName(name)).toBe(true);
  });

  it.each(["", "Fix", "-fix", "fix/login", "fix login", "x".repeat(65)])("isValidLaneName_should_reject_%s", (name) => {
    expect(isValidLaneName(name)).toBe(false);
  });

  it("suggestLaneName_should_slug_first_words_when_prompt_has_punctuation", () => {
    expect(suggestLaneName("Split the Login form, please!")).toBe("split-the-login-form");
    expect(isValidLaneName(suggestLaneName("Split the Login form, please!"))).toBe(true);
  });
});
