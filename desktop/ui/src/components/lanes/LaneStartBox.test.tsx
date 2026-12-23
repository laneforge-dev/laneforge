import { act, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import type { AttachmentsController } from "../attachments/useAttachments";
import { agentCatalogStore, initialAgentCatalogState, storeAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import { task } from "../../domain/tasks/taskFixtures";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { agentsStore, repositoriesStore, settingsStore } from "../../state/stores";
import { sessionDraftKey, useDraft } from "../../domain/drafts/drafts";
import { connectFakeHost } from "../../test/fakeHost";
import { agentCatalog, session, settings } from "../../test/fixtures";
import { LaneStartBox } from "./LaneStartBox";

const repository = { id: "repo-1", name: "chatly", path: "/repo", baseBranch: "main", mainLaneId: "main-repo-1", registeredAt: "", taskPrefix: "API" };
const lane = { id: "lane-1", repositoryId: "repo-1", radarLane: null };
const loginTask = task({ id: "task-login", number: 12, key: "API-12", title: "Fix OAuth login", status: "in-progress", laneIds: ["lane-1"] });
const docsTask = task({ id: "task-docs", number: 13, key: "API-13", title: "Write docs", status: "backlog" });

const attachments: AttachmentsController = { items: [], readyIds: [], uploading: false, add: () => undefined, remove: () => undefined, sent: () => undefined };

function prompt(): HTMLElement {
  return screen.getByLabelText("Start an agent in this lane");
}

function chips(): HTMLElement {
  return screen.getByRole("list", { name: "Task context" });
}

function postedBody(fetcher: ReturnType<typeof connectFakeHost>, path: string): unknown {
  const request = fetcher.mock.calls.find(([url, init]) => new URL(String(url)).pathname === path && init?.method === "POST");
  return request ? JSON.parse(String(request[1]?.body)) : undefined;
}

function Draft({ sessionId }: { sessionId: string }) {
  const [text] = useDraft(sessionDraftKey(sessionId));
  return <output data-testid="draft">{text}</output>;
}

function holdStart(response: { status: number; body: unknown }): () => void {
  let release: () => void = () => undefined;
  const held = new Promise<void>((resolve) => {
    release = resolve;
  });
  const fetcher = connectFakeHost({ "GET /api/tasks": { body: [] }, "POST /api/agents": response });
  const answer = fetcher.getMockImplementation()!;
  fetcher.mockImplementation(async (input, init) => {
    if (String(input).endsWith("/api/agents") && init?.method === "POST") {
      await held;
    }
    return answer(input, init);
  });
  return release;
}

describe("LaneStartBox", () => {
  beforeEach(() => {
    repositoriesStore.set([repository]);
    settingsStore.set(settings({ defaultMode: "acceptEdits" }));
    agentCatalogStore.set((current) => ({ ...current, catalog: agentCatalog() }));
    agentsStore.set({});
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { [loginTask.id]: loginTask, [docsTask.id]: docsTask } });
  });

  it("linked_tasks_should_be_preselected_and_the_text_field_should_stay_empty", () => {
    connectFakeHost({ "GET /api/tasks": { body: [loginTask, docsTask] } });
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    expect(within(chips()).getAllByTestId("task-chip")).toHaveLength(1);
    expect(chips()).toHaveTextContent("API-12Fix OAuth login");
    expect(prompt()).toHaveValue("");
    expect(screen.getByRole("button", { name: "Start agent" })).toBeEnabled();
  });

  it("start_with_linked_and_added_tasks_should_send_them_with_the_typed_text", async () => {
    const fetcher = connectFakeHost({
      "GET /api/tasks": { body: [loginTask, docsTask] },
      "POST /api/tasks/task-login/start-lane": {
        body: { task: loginTask, tasks: [loginTask, { ...docsTask, laneIds: ["lane-1"] }], laneId: "lane-1", sessionId: "session-1", sessionError: null }
      }
    });
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    await userEvent.click(screen.getByRole("button", { name: "Add task" }));
    await userEvent.click(await screen.findByRole("option", { name: /Write docs/ }));
    await userEvent.keyboard("{Escape}");
    expect(within(chips()).getAllByTestId("task-chip")).toHaveLength(2);
    await userEvent.click(screen.getByRole("button", { name: "Permission mode: Accept edits" }));
    await userEvent.click(await screen.findByRole("menuitemradio", { name: /Plan only/ }));
    await userEvent.type(prompt(), "Keep it small{Control>}{Enter}{/Control}");

    await waitFor(() =>
      expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toEqual({
        laneId: "lane-1",
        agent: "claude-code",
        permissionMode: "plan",
        additionalTaskIds: ["task-docs"],
        instructions: "Keep it small"
      })
    );
    expect(postedBody(fetcher, "/api/agents")).toBeUndefined();
    expect(prompt()).toHaveValue("");
  });

  it("start_with_only_a_task_should_not_need_typed_text", async () => {
    const fetcher = connectFakeHost({
      "GET /api/tasks": { body: [loginTask, docsTask] },
      "POST /api/tasks/task-login/start-lane": { body: { task: loginTask, tasks: [loginTask], laneId: "lane-1", sessionId: null, sessionError: { code: "Agent.CliMissing", text: "Claude is not installed.", values: {} } } }
    });
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));

    await waitFor(() => expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toEqual({ laneId: "lane-1", agent: "claude-code", permissionMode: "acceptEdits" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("Claude is not installed.");
  });

  it("removing_every_task_should_start_a_plain_agent_with_the_text", async () => {
    const fetcher = connectFakeHost({
      "GET /api/tasks": { body: [loginTask, docsTask] },
      "POST /api/agents": { status: 201, body: session({ id: "plain", laneId: "lane-1" }) }
    });
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    await userEvent.click(screen.getByRole("button", { name: "Remove task API-12" }));
    expect(within(chips()).queryAllByTestId("task-chip")).toHaveLength(0);
    expect(screen.getByRole("button", { name: "Start agent" })).toBeDisabled();
    await userEvent.type(prompt(), "Fix the login{Control>}{Enter}{/Control}");

    await waitFor(() => expect(postedBody(fetcher, "/api/agents")).toMatchObject({ laneId: "lane-1", prompt: "Fix the login", mode: "acceptEdits" }));
    expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toBeUndefined();
  });

  it("draft_should_belong_to_its_lane_and_come_back_after_navigation", async () => {
    connectFakeHost({ "GET /api/tasks": { body: [] } });
    const first = render(<LaneStartBox lane={lane} attachments={attachments} />);
    await userEvent.type(prompt(), "Plan the login");
    first.unmount();
    const other = render(<LaneStartBox lane={{ ...lane, id: "lane-2" }} attachments={attachments} />);
    expect(prompt()).toHaveValue("");
    other.unmount();
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    expect(prompt()).toHaveValue("Plan the login");
  });

  it("failed_start_should_put_the_text_and_the_tasks_back", async () => {
    connectFakeHost({
      "GET /api/tasks": { body: [loginTask, docsTask] },
      "POST /api/tasks/task-login/start-lane": {
        body: { task: loginTask, tasks: [loginTask], laneId: "lane-1", sessionId: null, sessionError: { code: "Agent.CliMissing", text: "Claude is not installed.", values: {} } }
      }
    });
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    await userEvent.type(prompt(), "Keep me{Control>}{Enter}{/Control}");

    expect(await screen.findByRole("alert")).toHaveTextContent("Claude is not installed.");
    expect(prompt()).toHaveValue("Keep me");
    expect(within(chips()).getAllByTestId("task-chip")).toHaveLength(1);
  });

  it("typed_text_should_still_be_there_after_the_box_was_closed", async () => {
    connectFakeHost({ "GET /api/tasks": { body: [] } });
    const { unmount } = render(<LaneStartBox lane={lane} attachments={attachments} />);
    await userEvent.type(prompt(), "Half a prompt");
    unmount();

    const { rerender } = render(<LaneStartBox lane={lane} attachments={attachments} />);
    expect(prompt()).toHaveValue("Half a prompt");

    rerender(<LaneStartBox lane={{ ...lane, id: "lane-2" }} attachments={attachments} />);
    expect(prompt()).toHaveValue("");
  });

  it("text_typed_during_the_start_should_become_the_draft_of_the_new_session", async () => {
    tasksStore.set({ ...initialTasksState, loaded: true });
    const release = holdStart({ status: 201, body: session({ id: "plain", laneId: "lane-1" }) });
    render(
      <>
        <LaneStartBox lane={lane} attachments={attachments} />
        <Draft sessionId="plain" />
      </>
    );

    await userEvent.type(prompt(), "First");
    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));
    expect(prompt()).toHaveFocus();
    expect(prompt()).toHaveValue("");
    await userEvent.keyboard("typed right after");
    release();

    await waitFor(() => expect(screen.getByTestId("draft")).toHaveTextContent("typed right after"));
    expect(prompt()).toHaveValue("");
  });

  it("failed_start_should_put_the_prompt_back_before_text_typed_meanwhile", async () => {
    tasksStore.set({ ...initialTasksState, loaded: true });
    const release = holdStart({ status: 500, body: { title: "Failed" } });
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    await userEvent.type(prompt(), "First");
    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));
    await userEvent.keyboard("Second");
    release();

    await waitFor(() => expect(prompt()).toHaveValue("First\nSecond"));
    expect(screen.getByRole("alert")).toBeInTheDocument();
  });

  it("start_with_tasks_should_wait_for_the_agent_catalog_and_then_send_every_task", async () => {
    agentCatalogStore.set({ ...initialAgentCatalogState, loading: true });
    tasksStore.set({ ...initialTasksState, loaded: true, byId: { [loginTask.id]: loginTask, [docsTask.id]: { ...docsTask, laneIds: ["lane-1"] } } });
    const fetcher = connectFakeHost({
      "POST /api/agents": { status: 201, body: session({ id: "plain", laneId: "lane-1" }) },
      "POST /api/tasks/task-login/start-lane": { body: { task: loginTask, tasks: [loginTask, docsTask], laneId: "lane-1", sessionId: "session-1", sessionError: null } }
    });
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    await userEvent.type(prompt(), "Keep it small{Control>}{Enter}{/Control}");

    expect(screen.getByRole("button", { name: "Start agent" })).toBeDisabled();
    expect(screen.getByLabelText("Start agent: Checking the installed agents.")).toBeInTheDocument();
    expect(prompt()).toHaveValue("Keep it small");
    expect(postedBody(fetcher, "/api/agents")).toBeUndefined();
    expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toBeUndefined();

    act(() => storeAgentCatalog(agentCatalog()));
    await userEvent.click(screen.getByRole("button", { name: "Start agent" }));

    await waitFor(() =>
      expect(postedBody(fetcher, "/api/tasks/task-login/start-lane")).toEqual({
        laneId: "lane-1",
        agent: "claude-code",
        permissionMode: "acceptEdits",
        additionalTaskIds: ["task-docs"],
        instructions: "Keep it small"
      })
    );
    expect(postedBody(fetcher, "/api/agents")).toBeUndefined();
  });

  it.each([
    ["a_failed_catalog", { ...initialAgentCatalogState, error: "Host is busy" }, "Start agent: Agent status could not be loaded: Host is busy"],
    ["a_catalog_that_loads_again", { ...initialAgentCatalogState, error: "Host is busy", loading: true }, "Start agent: Checking the installed agents."],
    ["an_empty_catalog", { ...initialAgentCatalogState, catalog: agentCatalog({ agents: [] }), loaded: true }, "Start agent: No agent was found. Check the agents in Settings."]
  ])("start_with_tasks_should_explain_%s", async (_, catalogState, reason) => {
    agentCatalogStore.set(catalogState);
    const fetcher = connectFakeHost({ "POST /api/agents": { status: 201, body: session({ id: "plain", laneId: "lane-1" }) } });
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    await userEvent.type(prompt(), "Go{Control>}{Enter}{/Control}");

    expect(screen.getByLabelText(reason)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Start agent" })).toBeDisabled();
    expect(postedBody(fetcher, "/api/agents")).toBeUndefined();
  });

  it("start_without_tasks_should_not_wait_for_the_agent_catalog", async () => {
    agentCatalogStore.set({ ...initialAgentCatalogState, loading: true });
    tasksStore.set({ ...initialTasksState, loaded: true });
    const fetcher = connectFakeHost({ "POST /api/agents": { status: 201, body: session({ id: "plain", laneId: "lane-1" }) } });
    render(<LaneStartBox lane={lane} attachments={attachments} />);

    await userEvent.type(prompt(), "Fix the login{Control>}{Enter}{/Control}");

    await waitFor(() => expect(postedBody(fetcher, "/api/agents")).toMatchObject({ laneId: "lane-1", prompt: "Fix the login", mode: "acceptEdits" }));
  });
});
