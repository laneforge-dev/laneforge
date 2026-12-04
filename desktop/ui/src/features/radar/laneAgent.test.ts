import { describe, expect, it } from "vitest";
import { lane, session } from "../../test/fixtures";
import { laneAgent } from "./laneAgent";

describe("laneAgent", () => {
  it("laneAgent_should_find_the_agent_inside_a_windows_worktree", () => {
    const windowsLane = lane({ worktreePath: "C:\\Users\\me\\.laneforge\\worktrees\\repo\\login\\" });
    const inside = session({ id: "inside", cwd: "C:\\Users\\me\\.laneforge\\worktrees\\repo\\login\\src" });
    const sibling = session({ id: "sibling", cwd: "C:\\Users\\me\\.laneforge\\worktrees\\repo\\login-2" });

    expect(laneAgent(windowsLane, [sibling, inside])?.id).toBe("inside");
    expect(laneAgent(windowsLane, [sibling])).toBeNull();
  });

  it("laneAgent_should_ignore_case_in_windows_worktree_paths", () => {
    const windowsLane = lane({ worktreePath: "C:\\Users\\Me\\.laneforge\\worktrees\\Repo\\Login" });
    const inside = session({ id: "inside", cwd: "c:\\users\\me\\.laneforge\\worktrees\\repo\\login\\src" });

    expect(laneAgent(windowsLane, [inside])?.id).toBe("inside");
  });
});
