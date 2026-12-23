import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { closeRenameLane, openRenameLane, renameLaneStore } from "../../domain/lanes/renameLane";
import { radarStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { lane, snapshot } from "../../test/fixtures";
import { RenameLaneDialog } from "./RenameLaneDialog";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const oauth = lane({ id: "lane-1", repositoryId: "repo-1", name: "OAuth refresh", branch: "lf/oauth-refresh" });

function patchBody(fetcher: ReturnType<typeof connectFakeHost>): unknown {
  const request = fetcher.mock.calls.find(([, init]) => init?.method === "PATCH");
  return request ? JSON.parse(String(request[1]?.body)) : undefined;
}

describe("RenameLaneDialog", () => {
  beforeEach(() => {
    closeRenameLane();
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [oauth] }) });
    toast.success.mockClear();
  });

  function openDialog() {
    render(<RenameLaneDialog />);
    act(() => openRenameLane({ repositoryId: "repo-1", laneId: "lane-1", name: oauth.name, branch: oauth.branch }));
  }

  it("renames_the_lane_and_keeps_the_branch", async () => {
    const fetcher = connectFakeHost({ "PATCH /api/repos/repo-1/lanes/lane-1": { body: { ...oauth, name: "Token refresh" } } });
    openDialog();

    const dialog = await screen.findByRole("dialog", { name: "Rename lane" });
    expect(dialog).toHaveTextContent("lf/oauth-refreshstays the same");
    const name = screen.getByLabelText("Name");
    expect(name).toHaveValue("OAuth refresh");
    await userEvent.clear(name);
    await userEvent.type(name, "  Token refresh ");
    await userEvent.click(screen.getByRole("button", { name: "Rename" }));

    await waitFor(() => expect(renameLaneStore.get()).toBeNull());
    expect(patchBody(fetcher)).toEqual({ name: "Token refresh" });
    expect(radarStore.get()["repo-1"].lanes[0]).toMatchObject({ name: "Token refresh", branch: "lf/oauth-refresh" });
  });

  it("shows_an_inline_error_for_an_invalid_name_without_calling_the_host", async () => {
    const fetcher = connectFakeHost({});
    openDialog();

    const name = await screen.findByLabelText("Name");
    await userEvent.clear(name);
    await userEvent.click(screen.getByRole("button", { name: "Rename" }));

    expect(screen.getByRole("alert")).toHaveTextContent("Enter a lane name.");
    await userEvent.type(name, "main");
    await userEvent.click(screen.getByRole("button", { name: "Rename" }));
    expect(screen.getByRole("alert")).toHaveTextContent("Use up to 80 characters on one line.");
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "PATCH")).toBe(false);
  });

  it("closes_without_a_request_when_the_name_is_unchanged", async () => {
    const fetcher = connectFakeHost({});
    openDialog();

    await userEvent.click(await screen.findByRole("button", { name: "Rename" }));

    await waitFor(() => expect(renameLaneStore.get()).toBeNull());
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "PATCH")).toBe(false);
  });

  it("shows_the_host_field_error_inline", async () => {
    connectFakeHost({
      "PATCH /api/repos/repo-1/lanes/lane-1": {
        status: 400,
        body: { title: "Validation failed", errorCode: "Validation.Failed", errors: { name: ["The host rejected this name."] } }
      }
    });
    openDialog();

    const name = await screen.findByLabelText("Name");
    await userEvent.type(name, " v2");
    await userEvent.click(screen.getByRole("button", { name: "Rename" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("The host rejected this name.");
    expect(renameLaneStore.get()).not.toBeNull();
  });

  it("keeps_the_name_and_uses_the_primary_button_while_it_closes", async () => {
    connectFakeHost({ "PATCH /api/repos/repo-1/lanes/lane-1": { body: { ...oauth, name: "Token refresh" } } });
    openDialog();

    const rename = await screen.findByRole("button", { name: "Rename" });
    expect(rename).toHaveAttribute("data-variant", "default");
    const name = screen.getByLabelText("Name");
    await userEvent.clear(name);
    await userEvent.type(name, "Token refresh");
    await userEvent.click(rename);

    await waitFor(() => expect(renameLaneStore.get()).toBeNull());
    expect(name).toHaveValue("Token refresh");
  });
});
