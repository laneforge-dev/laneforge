import { describe, expect, it } from "vitest";
import { branchSlug, isValidLaneName, shortenLaneName, taskBranchSlug, uniqueBranch } from "./laneName";

describe("laneName", () => {
  it.each(["fix-login", "Auth session refactor", "Fix: login / redirect (ß)", "x".repeat(80), "  padded  "])("isValidLaneName_should_accept_%s", (name) => {
    expect(isValidLaneName(name)).toBe(true);
  });

  it.each(["", "   ", "main", " Main ", "line\nbreak", "x".repeat(81)])("isValidLaneName_should_reject_%s", (name) => {
    expect(isValidLaneName(name)).toBe(false);
  });

  it.each([
    ["Auth session refactor", "auth-session-refactor"],
    ["  Fix: login / redirect!! ", "fix-login-redirect"],
    ["Café crème", "cafe-creme"],
    ["Größe ändern", "grosse-andern"],
    ["auth_session--refactor", "auth-session-refactor"],
    ["日本語", ""],
    ["", ""]
  ])("branchSlug_should_turn_%s_into_%s", (text, slug) => {
    expect(branchSlug(text)).toBe(slug);
  });

  it("branchSlug_should_cut_at_a_word_boundary", () => {
    expect(branchSlug("Refactor the authentication session handling across all services")).toBe("refactor-the-authentication-session-handling");
  });

  it("uniqueBranch_should_append_the_first_free_number", () => {
    const taken = new Set(["lf/feature", "lf/feature-2"]);

    expect(uniqueBranch("lf/", "feature", taken)).toBe("lf/feature-3");
    expect(uniqueBranch("lf/", "other", taken)).toBe("lf/other");
    expect(uniqueBranch("lf/", "", new Set())).toBe("lf/lane");
  });

  it("uniqueBranch_should_keep_the_suffix_within_48_characters", () => {
    const slug = "a".repeat(48);

    expect(uniqueBranch("lf/", slug, new Set([`lf/${slug}`]))).toBe(`lf/${"a".repeat(46)}-2`);
  });

  it("taskBranchSlug_should_start_with_the_key", () => {
    expect(taskBranchSlug("API-12", "Fix login")).toBe("api-12-fix-login");
    expect(taskBranchSlug("task-3", "日本語")).toBe("task-3");
  });

  it("shortenLaneName_should_flatten_line_breaks_and_cut_at_80", () => {
    expect(shortenLaneName(" one\ntwo ")).toBe("one two");
    expect(shortenLaneName("x".repeat(100))).toHaveLength(80);
  });
});
