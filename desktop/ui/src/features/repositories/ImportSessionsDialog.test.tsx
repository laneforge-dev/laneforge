import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import type { ScanSessionsResponse } from "../../api/types/sessionImports";
import { agentsStore, radarStore, repositoriesStore, uiStore } from "../../state/stores";
import { connectFakeHost } from "../../test/fakeHost";
import { lane, session, snapshot } from "../../test/fixtures";
import { ImportSessionsDialog } from "./ImportSessionsDialog";
import { InitializeGitDialog } from "./InitializeGitDialog";

const repository = { id: "repo-1", name: "chatly", path: "/code/chatly", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "" };
const recent = new Date().toISOString();

const scan: ScanSessionsResponse = {
  folders: [
    {
      path: "/code/chatly",
      state: "Registered",
      repositoryId: "repo-1",
      laneId: "main-repo-1",
      repositoryPath: "/code/chatly",
      sessions: [
        { agentId: "claude-code", externalSessionId: "fresh", title: "Fix login", lastActivityAt: recent, imported: false, sessionId: null, branch: "main", firstPrompt: "Fix the login redirect loop" },
        { agentId: "claude-code", externalSessionId: "second", title: "Tidy styles", lastActivityAt: recent, imported: false, sessionId: null, branch: "main", firstPrompt: "Tidy the CSS" },
        { agentId: "codex", externalSessionId: "done", title: "Add tests", lastActivityAt: recent, imported: true, sessionId: "agent-9" }
      ]
    },
    {
      path: "/code/other",
      state: "GitRepository",
      repositoryId: null,
      laneId: null,
      repositoryPath: "/code/other",
      sessions: [{ agentId: "claude-code", externalSessionId: "other", title: "Refactor", lastActivityAt: recent, imported: false, sessionId: null }]
    },
    {
      path: "/scratch",
      state: "NotGit",
      repositoryId: null,
      laneId: null,
      repositoryPath: null,
      sessions: [{ agentId: "codex", externalSessionId: "scratch", title: null, lastActivityAt: recent, imported: false, sessionId: null }]
    }
  ]
};

function postedBody(fetcher: ReturnType<typeof connectFakeHost>, path: string): unknown {
  const request = fetcher.mock.calls.find(([url, init]) => new URL(String(url)).pathname === path && init?.method === "POST");
  return request ? JSON.parse(String(request[1]?.body)) : undefined;
}

function folder(name: string): HTMLElement {
  return screen.getByRole("region", { name: `Folder ${name}` });
}

describe("ImportSessionsDialog", () => {
  beforeEach(() => {
    repositoriesStore.set([repository]);
    radarStore.set({ "repo-1": snapshot({ repositoryId: "repo-1", lanes: [lane({ id: "main", name: "main", kind: "Main", worktreePath: "/code/chatly" })] }) });
    agentsStore.set({});
    uiStore.set({ newLane: null, importSessions: { repositoryId: null }, scanFolder: null, initializeGit: null, commandMenuOpen: false, sidebarHidden: false });
    window.location.hash = "";
  });

  it("groups_sessions_by_folder_and_hides_sessions_already_in_laneforge", async () => {
    connectFakeHost({ "GET /api/session-imports": { body: scan } });
    render(<ImportSessionsDialog />);

    const chatly = await screen.findByRole("region", { name: "Folder chatly" });
    expect(within(chatly).getByText("chatly · lane main")).toBeInTheDocument();
    expect(within(chatly).queryByText("Add tests")).not.toBeInTheDocument();
    expect(within(chatly).queryAllByRole("checkbox", { checked: true })).toHaveLength(0);
    expect(within(folder("other")).getByRole("button", { name: "Add repository and import" })).toBeInTheDocument();
    expect(within(folder("scratch")).getByRole("button", { name: "Initialize Git here…" })).toBeInTheDocument();
    expect(within(folder("scratch")).getByText("Untitled session")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Import 0 sessions" })).toBeDisabled();
  });

  it("imports_the_selected_sessions_and_opens_the_first", async () => {
    const imported = session({ id: "agent-1", kind: "Observed", repositoryId: "repo-1", cwd: "/code/chatly", laneId: "main", externalSessionId: "fresh" });
    const fetcher = connectFakeHost({
      "GET /api/session-imports": { body: scan },
      "POST /api/session-imports": { body: { imported: [imported], skipped: [] } },
      "GET /api/repos/repo-1/radar": { body: snapshot({ repositoryId: "repo-1" }) }
    });
    render(<ImportSessionsDialog />);

    await userEvent.click(await screen.findByRole("checkbox", { name: /Fix login/ }));
    await userEvent.click(screen.getByRole("button", { name: "Import 1 session" }));

    await waitFor(() => expect(window.location.hash).toBe("#/sessions/agent-1"));
    expect(postedBody(fetcher, "/api/session-imports")).toEqual({ sessions: [{ agentId: "claude-code", externalSessionId: "fresh" }] });
    expect(agentsStore.get()["agent-1"]).toBeDefined();
    expect(uiStore.get().importSessions).toBeNull();
  });

  it("adds_a_git_folder_as_a_repository_before_importing", async () => {
    const added = { ...repository, id: "repo-2", name: "other", path: "/code/other" };
    const fetcher = connectFakeHost({
      "GET /api/session-imports": { body: scan },
      "POST /api/repos": { status: 201, body: added },
      "GET /api/repos/repo-2/radar": { body: snapshot({ repositoryId: "repo-2" }) },
      "POST /api/session-imports": { body: { imported: [session({ id: "agent-2", repositoryId: "repo-2" })], skipped: [] } }
    });
    render(<ImportSessionsDialog />);

    await userEvent.click(await screen.findByRole("checkbox", { name: /Refactor/ }));
    await userEvent.click(within(folder("other")).getByRole("button", { name: "Add repository and import" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/session-imports")).toEqual({ sessions: [{ agentId: "claude-code", externalSessionId: "other" }] }));
    expect(postedBody(fetcher, "/api/repos")).toEqual({ path: "/code/other", baseBranch: null });
    expect(repositoriesStore.get().map((candidate) => candidate.id)).toContain("repo-2");
  });

  it("initializes_git_for_a_plain_folder_after_confirmation_and_then_imports", async () => {
    const initialized = { ...repository, id: "repo-3", name: "scratch", path: "/scratch" };
    const fetcher = connectFakeHost({
      "GET /api/session-imports": { body: scan },
      "POST /api/repos/initialize": { status: 201, body: initialized },
      "GET /api/repos/repo-3/radar": { body: snapshot({ repositoryId: "repo-3" }) },
      "POST /api/session-imports": { body: { imported: [session({ id: "agent-3", repositoryId: "repo-3" })], skipped: [] } }
    });
    render(
      <>
        <ImportSessionsDialog />
        <InitializeGitDialog />
      </>
    );

    await userEvent.click(await screen.findByRole("checkbox", { name: /Untitled session/ }));
    await userEvent.click(within(folder("scratch")).getByRole("button", { name: "Initialize Git here…" }));
    expect(postedBody(fetcher, "/api/repos/initialize")).toBeUndefined();
    await userEvent.click(await screen.findByRole("button", { name: "Initialize Git" }));

    await waitFor(() => expect(window.location.hash).toBe("#/sessions/agent-3"));
    expect(postedBody(fetcher, "/api/repos/initialize")).toEqual({ path: "/scratch" });
    expect(postedBody(fetcher, "/api/session-imports")).toEqual({ sessions: [{ agentId: "codex", externalSessionId: "scratch" }] });
  });

  it("searches_by_title_prompt_folder_and_branch", async () => {
    connectFakeHost({ "GET /api/session-imports": { body: scan } });
    render(<ImportSessionsDialog />);
    await screen.findByRole("region", { name: "Folder chatly" });
    const search = screen.getByRole("searchbox", { name: "Search sessions" });

    await userEvent.type(search, "redirect loop");
    expect(screen.getByRole("checkbox", { name: "Select Fix login" })).toBeInTheDocument();
    expect(screen.queryByRole("checkbox", { name: "Select Tidy styles" })).not.toBeInTheDocument();
    expect(screen.queryByRole("region", { name: "Folder other" })).not.toBeInTheDocument();

    await userEvent.clear(search);
    await userEvent.type(search, "/scratch");
    expect(screen.getByRole("region", { name: "Folder scratch" })).toBeInTheDocument();
    expect(screen.queryByRole("region", { name: "Folder chatly" })).not.toBeInTheDocument();

    await userEvent.clear(search);
    await userEvent.type(search, "nothing like this");
    expect(screen.getByText("No sessions match your search.")).toBeInTheDocument();
  });

  it("expands_a_row_to_show_the_transcript_details", async () => {
    const fetcher = connectFakeHost({
      "GET /api/session-imports": { body: scan },
      "GET /api/session-imports/claude-code/fresh": {
        body: {
          agentId: "claude-code",
          externalSessionId: "fresh",
          title: "Fix login",
          firstPrompt: "Fix the login redirect loop after the OAuth callback",
          messageCount: 14,
          model: "claude-sonnet-5-5",
          cwd: "/code/chatly",
          branch: "main",
          transcriptPath: "/home/.claude/projects/chatly/fresh.jsonl",
          lastActivityAt: recent,
          truncated: false
        }
      }
    });
    render(<ImportSessionsDialog />);

    const toggle = await screen.findByRole("button", { name: "Show details for Fix login" });
    await userEvent.click(toggle);

    expect(await screen.findByText("Fix the login redirect loop after the OAuth callback")).toBeInTheDocument();
    expect(screen.getByText("14")).toBeInTheDocument();
    expect(screen.getByText("claude-sonnet-5-5")).toBeInTheDocument();
    expect(screen.getByText("/home/.claude/projects/chatly/fresh.jsonl")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Hide details for Fix login" })).toHaveAttribute("aria-expanded", "true");

    await userEvent.click(screen.getByRole("button", { name: "Hide details for Fix login" }));
    await userEvent.click(screen.getByRole("button", { name: "Show details for Fix login" }));
    expect(fetcher.mock.calls.filter(([url]) => String(url).endsWith("/claude-code/fresh"))).toHaveLength(1);
  });

  it("selects_every_importable_session_of_a_folder_and_collapses_it", async () => {
    connectFakeHost({ "GET /api/session-imports": { body: scan } });
    render(<ImportSessionsDialog />);
    const chatly = await screen.findByRole("region", { name: "Folder chatly" });
    const all = within(chatly).getByRole("checkbox", { name: "Select all in chatly" });

    await userEvent.click(within(chatly).getByRole("checkbox", { name: "Select Fix login" }));
    expect(all).toBePartiallyChecked();

    await userEvent.click(all);
    expect(all).toBeChecked();
    expect(within(chatly).getByRole("checkbox", { name: "Select Tidy styles" })).toBeChecked();
    expect(screen.getByRole("button", { name: "Import 2 sessions" })).toBeEnabled();

    await userEvent.click(all);
    expect(screen.getByRole("button", { name: "Import 0 sessions" })).toBeDisabled();

    await userEvent.click(within(chatly).getByRole("button", { name: "Collapse chatly" }));
    expect(within(chatly).queryByRole("checkbox", { name: "Select Fix login" })).not.toBeInTheDocument();
    expect(within(chatly).getByRole("button", { name: "Expand chatly" })).toHaveAttribute("aria-expanded", "false");
  });

  it("groups_sessions_of_missing_folders_as_not_importable_with_the_reason", async () => {
    const gone: ScanSessionsResponse = {
      folders: [
        {
          path: "/tmp/old/checkout",
          state: "Missing",
          repositoryId: null,
          laneId: null,
          repositoryPath: null,
          sessions: [{ agentId: "claude-code", externalSessionId: "gone", title: "Old work", lastActivityAt: recent, imported: false, sessionId: null }]
        }
      ]
    };
    connectFakeHost({ "GET /api/session-imports": { body: gone } });
    render(<ImportSessionsDialog />);

    const group = await screen.findByRole("region", { name: "Sessions in folders that no longer exist" });
    expect(within(group).getByText("These folders were moved or deleted. Restore a folder to import its sessions.")).toBeInTheDocument();
    expect(within(group).queryByText("Old work")).not.toBeInTheDocument();
    expect(screen.getByText("No session can be imported: their folders no longer exist.")).toBeInTheDocument();

    await userEvent.click(within(group).getByRole("button", { name: "Show sessions in folders that no longer exist" }));
    expect(within(group).getByText("Old work")).toBeInTheDocument();
    expect(within(group).queryByRole("checkbox")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Import 0 sessions" })).toBeDisabled();
  });

  it("filters_to_one_repository_when_opened_from_its_menu", async () => {
    uiStore.set((current) => ({ ...current, importSessions: { repositoryId: "repo-1" } }));
    connectFakeHost({ "GET /api/session-imports": { body: scan } });
    render(<ImportSessionsDialog />);

    expect(await screen.findByRole("heading", { name: "Import sessions into chatly" })).toBeInTheDocument();
    expect(await screen.findByRole("region", { name: "Folder chatly" })).toBeInTheDocument();
    expect(screen.queryByRole("region", { name: "Folder other" })).not.toBeInTheDocument();
  });
});
