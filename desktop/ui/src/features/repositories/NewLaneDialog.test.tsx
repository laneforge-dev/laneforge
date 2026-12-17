import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import { radarStore, repositoriesStore, settingsStore, uiStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { codexAgent, catalogAgent, agentCatalog, displayText, lane, session, settings, snapshot } from "../../test/fixtures";
import { agentCatalogStore } from "../agentCatalog/agentCatalogStore";
import { NewLaneDialog } from "./NewLaneDialog";

const repository = { id: "repo-1", name: "chatly", path: "/repo", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" };

function postedBody(fetcher: ReturnType<typeof connectFakeHost>, path: string): unknown {
  const request = fetcher.mock.calls.find(([url, init]) => new URL(String(url)).pathname === path && init?.method === "POST");
  return request ? JSON.parse(String(request[1]?.body)) : undefined;
}

describe("NewLaneDialog", () => {
  beforeEach(() => {
    repositoriesStore.set([repository]);
    radarStore.set({});
    settingsStore.set(settings({ defaultMode: "plan" }));
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: "repo-1" }, commandMenuOpen: false, sidebarHidden: false });
    window.location.hash = "";
  });

  it("create_lane_should_show_errors_and_not_call_host_when_name_is_empty", async () => {
    const fetcher = connectFakeHost({});
    render(<NewLaneDialog />);

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(screen.getByText("Enter a lane name.")).toBeInTheDocument();
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("lane_name_should_disable_browser_text_correction", () => {
    connectFakeHost({});
    render(<NewLaneDialog />);

    const name = screen.getByLabelText("Lane name");
    expect(name).toHaveAttribute("autocapitalize", "none");
    expect(name).toHaveAttribute("autocorrect", "off");
    expect(name).toHaveAttribute("spellcheck", "false");
  });

  it("create_and_start_should_require_a_first_prompt", async () => {
    const fetcher = connectFakeHost({});
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("Lane name"), "empty");

    await userEvent.click(screen.getByRole("button", { name: "Create and start agent" }));

    expect(screen.getByText("Write a first prompt to start an agent.")).toBeInTheDocument();
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("open_should_ask_for_a_repository_when_none_is_selected", async () => {
    repositoriesStore.set([repository, { ...repository, id: "repo-2", name: "other" }]);
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: null }, commandMenuOpen: false, sidebarHidden: false });
    const fetcher = connectFakeHost({});
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("Lane name"), "lane");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(screen.getByLabelText("Repository")).toHaveValue("");
    expect(screen.getByText("Choose a repository.")).toBeInTheDocument();
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("agent_options_should_come_before_the_prompt", async () => {
    connectFakeHost({});
    render(<NewLaneDialog />);

    const mode = screen.getByLabelText("Permission mode");
    const firstPrompt = screen.getByLabelText("First prompt (optional)");
    expect(mode.compareDocumentPosition(firstPrompt) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(screen.getAllByText("Agent", { selector: "legend, label" })).toHaveLength(2);
    expect(screen.getByText("Agent", { selector: "legend" })).toHaveClass("sr-only");
    await userEvent.type(screen.getByLabelText("First prompt (optional)"), "Fix the login bug");

    expect(screen.getByLabelText("Lane name")).toHaveValue("fix-the-login-bug");
    expect(screen.getByText("lf/fix-the-login-bug")).toBeInTheDocument();
    expect(screen.getByLabelText("Permission mode")).toHaveValue("plan");
  });

  it("lane_name_should_show_inline_error_when_it_is_not_a_slug", async () => {
    connectFakeHost({});
    render(<NewLaneDialog />);

    await userEvent.type(screen.getByLabelText("Lane name"), "Bad Name");

    expect(screen.getByRole("alert")).toHaveTextContent("Use lowercase letters");
  });

  it("lane_name_should_show_inline_error_and_not_call_host_when_lane_exists", async () => {
    radarStore.set({ "repo-1": snapshot({ lanes: [lane({ id: "branch:lf/login", branch: "lf/login" })] }) });
    const fetcher = connectFakeHost({});
    render(<NewLaneDialog />);

    await userEvent.type(screen.getByLabelText("Lane name"), "login");
    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(screen.getByRole("alert")).toHaveTextContent("A lane with this name already exists.");
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("create_lane_should_show_host_conflict_inline", async () => {
    connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 409, body: { title: "Lane already exists", detail: "x", errorCode: "Lane.AlreadyExists" } }
    });
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("Lane name"), "taken");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(await screen.findByText("A lane with this name already exists. Choose another name.")).toBeInTheDocument();
    expect(uiStore.get().newLane).not.toBeNull();
  });

  it("create_lane_should_create_without_agent_close_and_open_the_lane", async () => {
    const fetcher = connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "lane-empty", name: "empty", branch: "lf/empty" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot({ lanes: [lane({ id: "lane-empty", name: "empty", branch: "lf/empty" })] }) }
    });
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("Lane name"), "empty");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(uiStore.get().newLane).toBeNull());
    expect(postedBody(fetcher, "/api/repos/repo-1/lanes")).toEqual({ name: "empty" });
    expect(postedBody(fetcher, "/api/agents")).toBeUndefined();
    expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-empty");
  });

  it("create_and_start_should_start_agent_in_the_new_lane_and_open_it", async () => {
    const fetcher = connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "lane-fix", name: "fix-login", branch: "lf/fix-login" }) },
      "POST /api/agents": { status: 201, body: session({ id: "new-agent", laneId: "lane-fix" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("First prompt (optional)"), "Fix login");
    await userEvent.click(screen.getByRole("checkbox", { name: /Concise responses/ }));

    await userEvent.click(screen.getByRole("button", { name: "Create and start agent" }));

    await waitFor(() => expect(window.location.hash).toBe("#/repositories/repo-1/lanes/lane-fix"));
    expect(postedBody(fetcher, "/api/repos/repo-1/lanes")).toEqual({ name: "fix-login" });
    expect(postedBody(fetcher, "/api/agents")).toEqual({
      agentId: "claude-code",
      laneId: "lane-fix",
      prompt: "Fix login",
      mode: "plan",
      conciseResponses: true,
      compactCommandOutput: false
    });
    expect(uiStore.get().newLane).toBeNull();
  });

  it("open_should_prefill_the_prompt_from_the_request", async () => {
    uiStore.set({ importSessions: null, scanFolder: null, initializeGit: null, newLane: { repositoryId: "repo-1", prompt: "Add dark mode" }, commandMenuOpen: false, sidebarHidden: false });
    connectFakeHost({});
    render(<NewLaneDialog />);

    expect(screen.getByLabelText("First prompt (optional)")).toHaveValue("Add dark mode");
    expect(screen.getByLabelText("Lane name")).toHaveValue("add-dark-mode");
  });

  it("create_and_start_should_accept_only_an_attached_screenshot", async () => {
    const fetcher = connectFakeHost({
      "POST /api/attachments": { status: 201, body: { id: "shot-1", name: "bug.png", mediaType: "image/png", sizeBytes: 3, kind: "Image" } },
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "lane-image", name: "image-bug", branch: "lf/image-bug" }) },
      "POST /api/agents": { status: 201, body: session({ id: "image-agent" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("Lane name"), "image-bug");

    await userEvent.upload(screen.getByTestId("attachment-picker"), new File(["png"], "bug.png", { type: "image/png" }));
    await waitFor(() => expect(screen.getByRole("button", { name: "Create and start agent" })).toBeEnabled());
    await userEvent.click(screen.getByRole("button", { name: "Create and start agent" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/agents")).toMatchObject({ prompt: "", attachmentIds: ["shot-1"] }));
    expect(fetcher.mock.calls.some(([url, init]) => String(url).includes("/api/attachments/") && init?.method === "DELETE")).toBe(false);
  });

  it("open_should_load_budget_status_and_show_warning_with_a_prompt", async () => {
    const fetcher = connectFakeHost({
      "GET /api/costs/budgets": {
        body: [{ period: "Day", limitUsd: 5, spentUsd: 4, projectedUsd: 6, state: "Warn", periodStart: "", periodEnd: "", atLimit: "Warn" }]
      }
    });
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("First prompt (optional)"), "Fix");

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
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "branch:lf/release-fix" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<NewLaneDialog />);

    const base = screen.getByLabelText("Base branch");
    await screen.findByRole("option", { name: "release/1.0" });
    expect(screen.queryByRole("option", { name: "lf/old" })).not.toBeInTheDocument();
    await userEvent.selectOptions(base, "release/1.0");
    await userEvent.type(screen.getByLabelText("Lane name"), "release-fix");
    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/repos/repo-1/lanes")).toEqual({ name: "release-fix", baseBranch: "release/1.0" }));
  });

  it("create_lane_should_show_unknown_base_branch_inline", async () => {
    connectFakeHost({
      "POST /api/repos/repo-1/lanes": {
        status: 400,
        body: { title: "Base branch not found", detail: "Base branch 'gone' was not found.", errorCode: "Repository.BaseBranchNotFound" }
      }
    });
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("Lane name"), "lane");

    await userEvent.click(screen.getByRole("button", { name: "Create lane" }));

    expect(await screen.findByText("Base branch 'gone' was not found.")).toBeInTheDocument();
  });

  it("create_and_start_should_offer_catalog_agents_and_send_the_choice", async () => {
    const fetcher = connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "lane-fix", name: "fix-login", branch: "lf/fix-login" }) },
      "POST /api/agents": { status: 201, body: session({ id: "new-agent", agentId: "codex", laneId: "lane-fix" }) },
      "GET /api/repos/repo-1/radar": { body: snapshot() }
    });
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("First prompt (optional)"), "Fix login");

    expect(screen.getByLabelText("Agent")).toHaveValue("claude-code");
    await userEvent.selectOptions(screen.getByLabelText("Agent"), "codex");
    await userEvent.click(screen.getByRole("button", { name: "Create and start agent" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/agents")).toMatchObject({ agentId: "codex", laneId: "lane-fix" }));
  });

  it("create_and_start_should_be_disabled_with_the_reason_when_the_agent_is_not_ready", async () => {
    agentCatalogStore.set((current) => ({
      ...current,
      catalog: agentCatalog({
        agents: [
          catalogAgent({ readiness: { ...catalogAgent().readiness, state: "NotReady", message: displayText("Sign in to Claude Code first.") } }),
          codexAgent()
        ]
      })
    }));
    connectFakeHost({});
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("First prompt (optional)"), "Fix login");

    const start = screen.getByRole("button", { name: "Create and start agent" });
    expect(start).toBeDisabled();
    expect(start).toHaveAttribute("title", "Sign in to Claude Code first.");
    expect(screen.getByText("Sign in to Claude Code first.")).toBeInTheDocument();
  });

  it("create_and_start_should_reuse_the_created_lane_when_the_start_fails", async () => {
    const fetcher = connectFakeHost({
      "POST /api/repos/repo-1/lanes": { status: 201, body: lane({ id: "lane-fix", name: "fix-login", branch: "lf/fix-login" }) },
      "POST /api/agents": { status: 409, body: { title: "Budget exceeded", detail: "The daily budget is used up.", errorCode: "Budget.Exceeded" } },
      "GET /api/repos/repo-1/radar": { body: snapshot({ lanes: [lane({ id: "lane-fix", name: "fix-login", branch: "lf/fix-login" })] }) }
    });
    render(<NewLaneDialog />);
    await userEvent.type(screen.getByLabelText("First prompt (optional)"), "Fix login");

    await userEvent.click(screen.getByRole("button", { name: "Create and start agent" }));
    expect(await screen.findByText("The daily budget is used up.")).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Create and start agent" }));

    await waitFor(() => expect(fetcher.mock.calls.filter(([url, init]) => String(url).endsWith("/api/agents") && init?.method === "POST")).toHaveLength(2));
    expect(fetcher.mock.calls.filter(([url, init]) => String(url).endsWith("/api/repos/repo-1/lanes") && init?.method === "POST")).toHaveLength(1);
  });
});
