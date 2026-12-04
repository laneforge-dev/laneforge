import { describe, expect, it } from "vitest";
import { baseName, containsSegment, isUnder, pathBefore, relativeTo, segments, segmentsAfter } from "./paths";

describe("segments", () => {
  it("segments_should_split_on_forward_slashes", () => {
    expect(segments("/Users/me/repo")).toEqual(["Users", "me", "repo"]);
  });

  it("segments_should_split_on_backslashes", () => {
    expect(segments("C:\\Users\\me\\repo")).toEqual(["C:", "Users", "me", "repo"]);
  });

  it("segments_should_split_mixed_separators", () => {
    expect(segments("C:\\Users/me\\repo/src")).toEqual(["C:", "Users", "me", "repo", "src"]);
  });

  it("segments_should_ignore_trailing_and_repeated_separators", () => {
    expect(segments("/a//b///")).toEqual(["a", "b"]);
    expect(segments("C:\\a\\\\b\\")).toEqual(["C:", "a", "b"]);
  });

  it("segments_should_handle_roots_and_unc_paths", () => {
    expect(segments("/")).toEqual([]);
    expect(segments("C:\\")).toEqual(["C:"]);
    expect(segments("\\\\server\\share\\repo")).toEqual(["server", "share", "repo"]);
    expect(segments("")).toEqual([]);
  });
});

describe("baseName", () => {
  it("baseName_should_return_last_segment_for_each_separator", () => {
    expect(baseName("/Users/me/repo")).toBe("repo");
    expect(baseName("C:\\Users\\me\\repo")).toBe("repo");
    expect(baseName("C:\\Users/me\\repo")).toBe("repo");
  });

  it("baseName_should_ignore_trailing_separators", () => {
    expect(baseName("/Users/me/repo/")).toBe("repo");
    expect(baseName("C:\\Users\\me\\repo\\")).toBe("repo");
    expect(baseName("C:\\Users\\me\\repo\\/")).toBe("repo");
  });

  it("baseName_should_keep_roots_readable", () => {
    expect(baseName("C:\\")).toBe("C:");
    expect(baseName("C:")).toBe("C:");
    expect(baseName("/")).toBe("/");
    expect(baseName("")).toBe("");
    expect(baseName("repo")).toBe("repo");
  });
});

describe("containsSegment", () => {
  it("containsSegment_should_match_whole_segments_in_order", () => {
    expect(containsSegment("/Users/me/.laneforge/worktrees/repo", ".laneforge", "worktrees")).toBe(true);
    expect(containsSegment("C:\\Users\\me\\.laneforge\\worktrees\\repo", ".laneforge", "worktrees")).toBe(true);
    expect(containsSegment("C:\\Users\\me/.laneforge\\worktrees/repo", ".laneforge", "worktrees")).toBe(true);
  });

  it("containsSegment_should_reject_partial_or_reordered_segments", () => {
    expect(containsSegment("/Users/me/.laneforge-old/worktrees", ".laneforge", "worktrees")).toBe(false);
    expect(containsSegment("/Users/me/worktrees/.laneforge", ".laneforge", "worktrees")).toBe(false);
    expect(containsSegment("/Users/me/.laneforge/x/worktrees", ".laneforge", "worktrees")).toBe(false);
  });
});

describe("segmentsAfter and pathBefore", () => {
  it("segmentsAfter_should_return_the_segments_following_the_run", () => {
    expect(segmentsAfter("C:\\Users\\me\\.laneforge\\worktrees\\repo-1\\login\\", ".laneforge", "worktrees")).toEqual(["repo-1", "login"]);
    expect(segmentsAfter("/Users/me/.laneforge/worktrees", ".laneforge", "worktrees")).toEqual([]);
    expect(segmentsAfter("/Users/me/repo", ".laneforge", "worktrees")).toBeNull();
  });

  it("pathBefore_should_keep_the_native_prefix", () => {
    expect(pathBefore("/Users/me/repo/.claude/worktrees/x", ".claude", "worktrees")).toBe("/Users/me/repo");
    expect(pathBefore("C:\\Users\\me\\repo\\.claude\\worktrees\\x", ".claude", "worktrees")).toBe("C:\\Users\\me\\repo");
    expect(pathBefore("C:\\repo/.claude\\worktrees\\x", ".claude", "worktrees")).toBe("C:\\repo");
    expect(pathBefore("/Users/me/repo", ".claude", "worktrees")).toBeNull();
  });
});

describe("isUnder and relativeTo", () => {
  it("isUnder_should_compare_by_segments", () => {
    expect(isUnder("/lanes/repo/login/src", "/lanes/repo/login/")).toBe(true);
    expect(isUnder("C:\\lanes\\repo\\login\\src", "C:\\lanes\\repo\\login")).toBe(true);
    expect(isUnder("C:\\lanes\\repo\\login", "C:/lanes/repo/login/")).toBe(true);
    expect(isUnder("C:\\lanes\\repo\\login-2", "C:\\lanes\\repo\\login")).toBe(false);
    expect(isUnder("D:\\lanes\\repo\\login", "C:\\lanes\\repo\\login")).toBe(false);
  });

  it("relativeTo_should_return_a_slash_joined_path_inside_the_root", () => {
    expect(relativeTo("/lanes/repo/login", "/lanes/repo/login/src/a.ts")).toBe("src/a.ts");
    expect(relativeTo("C:\\lanes\\repo\\login\\", "C:\\lanes\\repo\\login\\src\\a.ts")).toBe("src/a.ts");
    expect(relativeTo("C:\\lanes\\repo\\login", "C:\\lanes\\repo\\login")).toBeNull();
    expect(relativeTo("C:\\lanes\\repo\\login", "C:\\elsewhere\\a.ts")).toBeNull();
  });
});
