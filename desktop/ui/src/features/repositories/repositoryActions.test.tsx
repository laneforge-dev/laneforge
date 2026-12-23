import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { LaneEntry, RepositoryLanes } from "../../domain/lanes/laneModel";
import { repository, session } from "../../test/fixtures";
import { connectFakeHost } from "../../test/fakeHost";
import { RepositoryActionsMenu } from "./repositoryActions";

function entry(id: string, name: string, runs: LaneEntry["runs"] = []): LaneEntry {
  return { repositoryId: "repo-1", repositoryName: "web-app", id, name, branch: `lf/${id}`, isMain: false, radarLane: null, runs, status: "idle", archived: false };
}

const group: RepositoryLanes = {
  repository: repository({ id: "repo-1", name: "web-app" }),
  loading: false,
  mainLane: null,
  lanes: [
    entry("checkout", "Checkout redesign", [session({ id: "live", laneId: "checkout", repositoryId: "repo-1", kind: "Managed", status: "Running", isLive: true })]),
    entry("header", "Fix header"),
    entry("dark", "Dark mode")
  ]
};

describe("RepositoryActionsMenu", () => {
  it("shows_icons_a_separator_before_destructive_items_and_explains_lanes_left_out_of_archive_all", async () => {
    connectFakeHost({});
    render(
      <TooltipProvider>
        <RepositoryActionsMenu group={group} />
      </TooltipProvider>
    );

    await userEvent.click(screen.getByRole("button", { name: "More actions for web-app" }));
    const menu = await screen.findByRole("menu");
    expect(within(menu).getAllByRole("menuitem").map((item) => item.textContent)).toEqual([
      "New lane…",
      "Import sessions…",
      "Archive all lanes…",
      "Delete all lanes…",
      "Remove repository…"
    ]);
    expect(within(menu).getAllByRole("menuitem").every((item) => item.querySelector("svg") !== null)).toBe(true);
    expect(within(menu).getAllByRole("separator")).toHaveLength(1);

    await userEvent.click(within(menu).getByRole("menuitem", { name: "Archive all lanes…" }));

    const dialog = await screen.findByRole("alertdialog");
    expect(dialog).toHaveTextContent("Archive all 2 lanes in web-app?");
    expect(dialog).toHaveTextContent("Checkout redesign stays because its agent is still running.");
  });
});
