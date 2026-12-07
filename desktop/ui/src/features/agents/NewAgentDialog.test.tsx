import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import { repositoriesStore, settingsStore, uiStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { session } from "../../test/fixtures";
import { NewAgentDialog } from "./NewAgentDialog";

describe("NewAgentDialog", () => {
  beforeEach(() => {
    repositoriesStore.set([{ id: "repo-1", name: "chatly", path: "/repo", baseBranch: "main", registeredAt: "" }]);
    settingsStore.set({ defaultMode: "plan", claudePath: null, codexPath: null });
    uiStore.set({ newAgentOpen: true, commandMenuOpen: false, sidebarHidden: false });
  });

  it("submit_should_show_errors_and_not_call_host_when_fields_are_empty", async () => {
    const fetcher = connectFakeHost({});
    render(<NewAgentDialog />);

    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));

    expect(screen.getByText("Describe the task for the agent.")).toBeInTheDocument();
    expect(screen.getByText("Enter a lane name.")).toBeInTheDocument();
    expect(fetcher.mock.calls.map(([url]) => new URL(String(url)).pathname).sort()).toEqual(["/api/costs/budgets", "/api/repos/repo-1/branches"]);
  });

  it("typing_should_suggest_lane_name_and_use_default_mode_from_settings", async () => {
    connectFakeHost({});
    render(<NewAgentDialog />);

    await userEvent.type(screen.getByLabelText("Task"), "Fix the login bug");

    expect(screen.getByLabelText("Lane name")).toHaveValue("fix-the-login-bug");
    expect(screen.getByText("lf/fix-the-login-bug")).toBeInTheDocument();
    expect(screen.getByLabelText("Permission mode")).toHaveValue("plan");
  });

  it("lane_name_should_show_inline_error_when_it_is_not_a_slug", async () => {
    connectFakeHost({});
    render(<NewAgentDialog />);

    await userEvent.type(screen.getByLabelText("Lane name"), "Bad Name");

    expect(screen.getByRole("alert")).toHaveTextContent("Use lowercase letters");
  });

  it("submit_should_show_lane_conflict_when_host_returns_lane_already_exists", async () => {
    connectFakeHost({
      "POST /api/agents": { status: 409, body: { title: "Lane already exists", detail: "x", errorCode: "Lane.AlreadyExists" } }
    });
    render(<NewAgentDialog />);
    await userEvent.type(screen.getByLabelText("Task"), "Fix login");

    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));

    expect(await screen.findByText("A lane with this name already exists. Choose another name.")).toBeInTheDocument();
  });

  it("submit_should_send_optimization_settings_when_selected", async () => {
    const fetcher = connectFakeHost({ "POST /api/agents": { status: 201, body: session({ id: "optimized-agent" }) } });
    render(<NewAgentDialog />);
    await userEvent.type(screen.getByLabelText("Task"), "Fix login");
    await userEvent.click(screen.getByRole("checkbox", { name: /Concise responses/ }));
    await userEvent.click(screen.getByRole("checkbox", { name: /Compact command output/ }));
    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));

    const request = fetcher.mock.calls.find(([url]) => String(url).endsWith("/api/agents"));
    expect(JSON.parse(String(request?.[1]?.body))).toMatchObject({
      conciseResponses: true,
      compactCommandOutput: true
    });
  });

  it("submit_should_start_agent_close_and_navigate_when_host_accepts", async () => {
    const fetcher = connectFakeHost({ "POST /api/agents": { status: 201, body: session({ id: "new-agent" }) } });
    render(<NewAgentDialog />);
    await userEvent.type(screen.getByLabelText("Task"), "Fix login");

    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));

    const request = fetcher.mock.calls.find(([url]) => String(url).endsWith("/api/agents"));
    expect(JSON.parse(String(request?.[1]?.body))).toEqual({
      vendor: "ClaudeCode",
      repositoryId: "repo-1",
      laneName: "fix-login",
      prompt: "Fix login",
      mode: "plan",
      conciseResponses: false,
      compactCommandOutput: false
    });
    expect(uiStore.get().newAgentOpen).toBe(false);
    expect(window.location.hash).toBe("#/agent/new-agent");
  });

  it("submit_should_start_with_only_an_attached_screenshot", async () => {
    const fetcher = connectFakeHost({
      "POST /api/attachments": { status: 201, body: { id: "shot-1", name: "bug.png", mediaType: "image/png", sizeBytes: 3, kind: "Image" } },
      "POST /api/agents": { status: 201, body: session({ id: "image-agent" }) }
    });
    render(<NewAgentDialog />);
    await userEvent.type(screen.getByLabelText("Lane name"), "image-bug");

    await userEvent.upload(screen.getByTestId("attachment-picker"), new File(["png"], "bug.png", { type: "image/png" }));
    await waitFor(() => expect(screen.getByRole("button", { name: "Start agent" })).toBeEnabled());
    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));

    const request = fetcher.mock.calls.find(([url]) => String(url).endsWith("/api/agents"));
    expect(JSON.parse(String(request?.[1]?.body))).toMatchObject({ prompt: "", attachmentIds: ["shot-1"] });
    expect(fetcher.mock.calls.some(([url, init]) => String(url).includes("/api/attachments/") && init?.method === "DELETE")).toBe(false);
  });

  it("open_should_load_budget_status_and_show_warning", async () => {
    const fetcher = connectFakeHost({
      "GET /api/costs/budgets": {
        body: [{ period: "Day", limitUsd: 5, spentUsd: 4, projectedUsd: 6, state: "Warn", periodStart: "", periodEnd: "" }]
      }
    });

    render(<NewAgentDialog />);

    expect(await screen.findByRole("status")).toHaveTextContent("Today: $4.00 of your $5.00 budget is used.");
    expect(fetcher).toHaveBeenCalledWith(
      expect.stringContaining("/api/costs/budgets?tzOffset="),
      expect.objectContaining({ method: "GET" })
    );
  });

  it("open_should_offer_repository_branches_and_send_the_chosen_base", async () => {
    const fetcher = connectFakeHost({
      "GET /api/repos/repo-1/branches": {
        body: {
          repositoryId: "repo-1",
          baseBranch: "main",
          branches: [
            { name: "main", headCommit: "a", isBase: true, isLane: false },
            { name: "release/1.0", headCommit: "b", isBase: false, isLane: false },
            { name: "lf/old", headCommit: "c", isBase: false, isLane: true }
          ]
        }
      },
      "POST /api/agents": { status: 201, body: session({ id: "new-agent" }) }
    });
    render(<NewAgentDialog />);

    const base = screen.getByLabelText("Base branch");
    await screen.findByRole("option", { name: "release/1.0" });
    expect(screen.queryByRole("option", { name: "lf/old" })).not.toBeInTheDocument();
    await userEvent.selectOptions(base, "release/1.0");
    await userEvent.type(screen.getByLabelText("Task"), "Fix login");
    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));

    const request = fetcher.mock.calls.find(([url]) => String(url).endsWith("/api/agents"));
    expect(JSON.parse(String(request?.[1]?.body))).toMatchObject({ baseBranch: "release/1.0" });
  });
});
