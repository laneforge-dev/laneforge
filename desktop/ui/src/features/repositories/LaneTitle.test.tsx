import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { radarStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { lane, snapshot } from "../../test/fixtures";
import { LaneTitle } from "./LaneTitle";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const oauth = lane({ id: "lane-1", repositoryId: "repo-1", name: "OAuth refresh", branch: "lf/oauth-refresh" });

function entry(overrides: Partial<LaneEntry> = {}): LaneEntry {
  return {
    repositoryId: "repo-1",
    repositoryName: "api",
    id: oauth.id,
    name: oauth.name,
    branch: oauth.branch,
    isMain: false,
    radarLane: oauth,
    runs: [],
    status: "idle",
    archived: false,
    ...overrides
  };
}

function patches(fetcher: ReturnType<typeof connectFakeHost>) {
  return fetcher.mock.calls.filter(([, init]) => init?.method === "PATCH").map(([, init]) => JSON.parse(String(init?.body)));
}

describe("LaneTitle", () => {
  beforeEach(() => {
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [oauth] }) });
    toast.success.mockClear();
    toast.error.mockClear();
  });

  it("shows_the_name_in_sans_with_the_branch_as_its_tooltip", async () => {
    connectFakeHost({});
    render(<LaneTitle lane={entry()} />);

    const name = screen.getByText("OAuth refresh");
    expect(name).not.toHaveClass("font-mono");
    expect(name).toHaveAttribute("data-branch", "lf/oauth-refresh");
    await userEvent.hover(name);
    expect(await screen.findByRole("tooltip")).toHaveTextContent("lf/oauth-refresh");
  });

  it("double_click_edits_inline_and_enter_saves", async () => {
    const fetcher = connectFakeHost({ "PATCH /api/repos/repo-1/lanes/lane-1": { body: { ...oauth, name: "Token refresh" } } });
    render(<LaneTitle lane={entry()} />);

    fireEvent.doubleClick(screen.getByTestId("lane-title"));
    const input = screen.getByRole("textbox", { name: "Lane name" });
    await waitFor(() => expect(input).toHaveFocus());
    await userEvent.clear(input);
    await userEvent.type(input, "Token refresh{Enter}");

    await waitFor(() => expect(screen.queryByRole("textbox", { name: "Lane name" })).not.toBeInTheDocument());
    expect(patches(fetcher)).toEqual([{ name: "Token refresh" }]);
    expect(radarStore.get()["repo-1"].lanes[0].name).toBe("Token refresh");
  });

  it("escape_cancels_the_inline_edit_without_a_request", async () => {
    const fetcher = connectFakeHost({});
    render(<LaneTitle lane={entry()} />);

    fireEvent.doubleClick(screen.getByTestId("lane-title"));
    const input = screen.getByRole("textbox", { name: "Lane name" });
    await userEvent.type(input, " draft{Escape}");

    expect(screen.queryByRole("textbox", { name: "Lane name" })).not.toBeInTheDocument();
    expect(screen.getByText("OAuth refresh")).toBeInTheDocument();
    expect(patches(fetcher)).toEqual([]);
  });

  it("enter_with_an_invalid_name_keeps_editing_with_an_error", async () => {
    const fetcher = connectFakeHost({});
    render(<LaneTitle lane={entry()} />);

    fireEvent.doubleClick(screen.getByTestId("lane-title"));
    const input = screen.getByRole("textbox", { name: "Lane name" });
    await userEvent.clear(input);
    await userEvent.type(input, "{Enter}");

    expect(screen.getByRole("alert")).toHaveTextContent("Enter a lane name.");
    expect(input).toHaveAttribute("aria-invalid", "true");
    expect(patches(fetcher)).toEqual([]);
  });

  it("the_main_lane_cannot_be_renamed_inline", () => {
    connectFakeHost({});
    render(<LaneTitle lane={entry({ id: "main-1", name: "Main", branch: "main", isMain: true })} />);

    fireEvent.doubleClick(screen.getByTestId("lane-title"));

    expect(screen.queryByRole("textbox")).not.toBeInTheDocument();
    expect(screen.getByText("Main")).not.toHaveAttribute("data-branch");
  });
});
