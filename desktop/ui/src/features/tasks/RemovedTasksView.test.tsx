import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { toast } from "sonner";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import { TopbarSlotContext } from "../../components/shell/TopbarSlot";
import { task } from "../../domain/tasks/taskFixtures";
import { connectFakeHost } from "../../test/fakeHost";
import { hostStore } from "../../state/stores";
import { RemovedTasksView, type RemovedKind } from "./RemovedTasksView";

function view(embedded: boolean, onBack: () => void = () => undefined, kind: RemovedKind = "archive") {
  return render(
    <TooltipProvider>
      <TopbarSlotContext.Provider value={null}>
        <RemovedTasksView kind={kind} repositoryId="repo-1" repositoryNames={new Map()} embedded={embedded} onBack={onBack} />
      </TopbarSlotContext.Provider>
    </TooltipProvider>
  );
}

describe("RemovedTasksView", () => {
  beforeEach(() => {
    connectFakeHost({ "GET /api/tasks/archived": { body: { items: [], nextCursor: null } } });
  });

  afterEach(() => hostStore.set({ kind: "starting" }));

  it("shows_a_page_header_on_its_own_page", async () => {
    view(false);

    expect(await screen.findByText("Nothing archived")).toBeInTheDocument();
    expect(screen.getByRole("banner")).toHaveTextContent("Archive");
    expect(screen.getByRole("heading", { level: 2, name: "Archive" })).toBeInTheDocument();
  });

  it("shows_an_inline_bar_instead_of_a_second_page_header_inside_a_tab", async () => {
    const onBack = vi.fn();
    view(true, onBack);

    expect(await screen.findByText("Nothing archived")).toBeInTheDocument();
    expect(screen.queryByRole("banner")).not.toBeInTheDocument();
    expect(screen.queryByRole("heading", { level: 2, name: "Archive" })).not.toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 3, name: "Archive" })).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Back to tasks" }));
    expect(onBack).toHaveBeenCalled();
  });

  it.each([
    { from: "trash" as const, archivedAt: null, message: "API-1 restored" },
    { from: "trash" as const, archivedAt: "2026-12-10T09:00:00Z", message: "API-1 restored to the archive" },
    { from: "archive" as const, archivedAt: "2026-12-10T09:00:00Z", message: "API-1 restored" }
  ])("says $message for a task restored from the $from", async ({ from, archivedAt, message }) => {
    const success = vi.spyOn(toast, "success").mockReturnValue("toast");
    const removed = task({ archivedAt, deletedAt: from === "trash" ? "2026-12-18T09:00:00Z" : null });
    const restored = from === "trash" ? { ...removed, deletedAt: null } : { ...removed, archivedAt: null };
    const action = from === "trash" ? "restore" : "unarchive";
    connectFakeHost({
      [`GET /api/tasks/${from === "trash" ? "trash" : "archived"}`]: { body: { items: [removed], nextCursor: null } },
      [`POST /api/tasks/task-1/${action}`]: { body: restored }
    });
    view(false, undefined, from);

    fireEvent.click(await screen.findByRole("button", { name: "Restore API-1" }));

    await waitFor(() => expect(success).toHaveBeenCalledWith(message, expect.anything()));
    success.mockRestore();
  });
});
