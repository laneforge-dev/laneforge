import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { ApiClient } from "../../api/apiClient";
import type { LaneGitStatus } from "../../api/types/laneGit";
import { hostStore } from "../../state/stores";
import { laneGitStore, refreshLaneGitStatus, useLaneGit } from "./laneGitStore";

describe("useLaneGit", () => {
  const getLaneGitStatus = vi.fn<() => Promise<LaneGitStatus>>();

  beforeEach(() => {
    vi.useFakeTimers();
    laneGitStore.set({});
    getLaneGitStatus.mockReset().mockResolvedValue({} as LaneGitStatus);
    const client = { getLaneGitStatus, getLanePullRequest: () => Promise.reject(new Error("no pull request")) };
    hostStore.set({ kind: "connected", client: client as unknown as ApiClient, streamConnected: true });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  async function showLane() {
    const view = renderHook(({ revision }) => useLaneGit("repo-1", "lane-1", revision), { initialProps: { revision: "r1" } });
    await advance(0);
    getLaneGitStatus.mockClear();
    return view;
  }

  function advance(milliseconds: number): Promise<void> {
    return act(async () => {
      await vi.advanceTimersByTimeAsync(milliseconds);
    });
  }

  function finishGitAction(): Promise<void> {
    return act(() => refreshLaneGitStatus("repo-1", "lane-1"));
  }

  it("loads_once_when_a_git_action_refreshes_before_a_new_revision_settles", async () => {
    const view = await showLane();

    view.rerender({ revision: "r2" });
    await advance(57);
    await finishGitAction();
    await advance(1_000);

    expect(getLaneGitStatus).toHaveBeenCalledTimes(1);
  });

  it("loads_again_when_the_revision_changes_after_a_git_action", async () => {
    const view = await showLane();

    await finishGitAction();
    view.rerender({ revision: "r2" });
    await advance(300);

    expect(getLaneGitStatus).toHaveBeenCalledTimes(2);
  });

  it("loads_the_new_revision_when_the_refresh_of_the_git_action_failed", async () => {
    const view = await showLane();
    getLaneGitStatus.mockRejectedValueOnce(new Error("offline"));

    view.rerender({ revision: "r2" });
    await finishGitAction();
    await advance(300);

    expect(getLaneGitStatus).toHaveBeenCalledTimes(2);
    expect(view.result.current.error).toBeNull();
  });
});
