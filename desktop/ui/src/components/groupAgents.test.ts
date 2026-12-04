import { describe, expect, it } from "vitest";
import type { Repository } from "../api/types/repositories";
import { session as agent } from "../test/fixtures";
import { groupAgents, noLimits, repositoryRoot } from "./groupAgents";

describe("repositoryRoot", () => {
  it("repositoryRoot_should_detect_laneforge_lanes_for_both_separators", () => {
    expect(repositoryRoot("/Users/me/.laneforge/worktrees/repo-1/login")).toBe("laneforge:repo-1");
    expect(repositoryRoot("C:\\Users\\me\\.laneforge\\worktrees\\repo-1\\login")).toBe("laneforge:repo-1");
    expect(repositoryRoot("C:\\Users\\me/.laneforge\\worktrees/repo-1\\login\\")).toBe("laneforge:repo-1");
  });

  it("repositoryRoot_should_cut_claude_worktrees_back_to_the_repository", () => {
    expect(repositoryRoot("/Users/me/repo/.claude/worktrees/x")).toBe("/Users/me/repo");
    expect(repositoryRoot("C:\\Users\\me\\repo\\.claude\\worktrees\\x")).toBe("C:\\Users\\me\\repo");
  });

  it("repositoryRoot_should_trim_trailing_separators_otherwise", () => {
    expect(repositoryRoot("/Users/me/repo/")).toBe("/Users/me/repo");
    expect(repositoryRoot("C:\\Users\\me\\repo\\")).toBe("C:\\Users\\me\\repo");
  });
});

describe("groupAgents on Windows", () => {
  const session = (id: string, cwd: string) => agent({ id, cwd, repositoryId: null, laneId: null });
  const repository: Repository = { id: "r1", name: "repo", path: "C:\\Users\\me\\repo\\", baseBranch: "main", registeredAt: "2026-11-23T10:00:00Z" };

  it("groupAgents_should_group_windows_worktree_agents_under_their_repository", () => {
    const groups = groupAgents([session("a", "C:\\Users\\me\\repo\\src"), session("b", "C:\\Users\\me\\repo\\.claude\\worktrees\\x")], [repository], noLimits);

    expect(groups).toHaveLength(1);
    expect(groups[0]).toMatchObject({ key: "repo:r1", name: "repo" });
  });

  it("groupAgents_should_group_windows_agents_with_different_casing", () => {
    const groups = groupAgents([session("a", "c:\\users\\ME\\Repo\\src"), session("b", "C:\\Users\\me\\REPO\\.Claude\\Worktrees\\x")], [repository], noLimits);

    expect(groups).toHaveLength(1);
    expect(groups[0]).toMatchObject({ key: "repo:r1", name: "repo" });
    expect(repositoryRoot("C:\\Users\\Me\\.Laneforge\\Worktrees\\Repo-1\\Login")).toBe("laneforge:Repo-1");
  });

  it("groupAgents_should_name_unknown_windows_folders_and_lanes", () => {
    const groups = groupAgents(
      [session("a", "D:\\work\\other\\"), session("b", `C:\\Users\\me\\.laneforge\\worktrees\\lane-${"a".repeat(32)}\\login`)],
      [],
      noLimits
    );

    expect(groups.map((group) => group.name).sort()).toEqual(["lane", "other"]);
  });

  it("groupAgents_should_disambiguate_same_named_windows_folders_by_parent", () => {
    const groups = groupAgents([session("a", "C:\\one\\repo"), session("b", "D:\\two\\repo")], [], noLimits);

    expect(groups.map((group) => group.name).sort()).toEqual(["repo (one)", "repo (two)"]);
  });
});
