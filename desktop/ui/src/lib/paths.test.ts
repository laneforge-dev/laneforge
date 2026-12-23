import { describe, expect, it } from "vitest";
import { baseName, isAbsolutePath, isUnder, relativeTo, segments } from "./paths";

describe("isAbsolutePath", () => {
  it.each([
    ["/Users/me/repo", true],
    ["C:\\code\\repo", true],
    ["d:/code/repo", true],
    ["\\\\server\\share", true],
    ["relative/path", false],
    ["./repo", false],
    ["C:repo", false]
  ])("tells_whether_%s_is_absolute", (path, expected) => {
    expect(isAbsolutePath(path)).toBe(expected);
  });
});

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

describe("case on windows paths", () => {
  it("isUnder_should_ignore_case_for_windows_paths", () => {
    expect(isUnder("c:\\repo\\src", "C:\\Repo\\")).toBe(true);
    expect(isUnder("C:\\Users\\Me\\Repo\\src", "c:\\users\\me\\repo")).toBe(true);
    expect(isUnder("\\\\Server\\Share\\Repo", "\\\\server\\share")).toBe(true);
    expect(isUnder("c:\\repo-2", "C:\\Repo")).toBe(false);
  });

  it("isUnder_should_keep_case_for_posix_paths", () => {
    expect(isUnder("/Users/me/Repo/src", "/users/me/repo")).toBe(false);
    expect(isUnder("/Users/me/repo/src", "/Users/me/repo")).toBe(true);
  });

  it("relativeTo_should_keep_original_casing", () => {
    expect(relativeTo("c:\\repo", "C:\\Repo\\Src\\App.ts")).toBe("Src/App.ts");
    expect(baseName("C:\\Users\\Me\\Repo")).toBe("Repo");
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
