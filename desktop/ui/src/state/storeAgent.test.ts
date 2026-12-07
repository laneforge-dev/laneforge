import { beforeEach, describe, expect, it } from "vitest";
import { connectFakeHost } from "../test/fakeHost";
import { session } from "../test/fixtures";
import { refreshAgents, storeAgent } from "./actions";
import { handleServerEvent } from "./serverEventBridge";
import { agentsStore } from "./stores";

describe("storeAgent", () => {
  beforeEach(() => agentsStore.set({}));

  it("store_should_keep_higher_revision_when_older_snapshot_arrives_later", () => {
    storeAgent(session({ status: "Idle", revision: 5 }));
    storeAgent(session({ status: "Running", revision: 4 }));

    expect(agentsStore.get()["agent-1"].status).toBe("Idle");
  });

  it("store_should_replace_state_when_revision_is_higher", () => {
    storeAgent(session({ status: "Running", revision: 4 }));
    storeAgent(session({ status: "Idle", revision: 5 }));

    expect(agentsStore.get()["agent-1"].status).toBe("Idle");
  });

  it("store_should_keep_existing_state_when_revision_is_equal", () => {
    storeAgent(session({ status: "Idle", revision: 5 }));
    storeAgent(session({ status: "Running", revision: 5 }));

    expect(agentsStore.get()["agent-1"].status).toBe("Idle");
  });

  it("store_should_ignore_updated_at_when_revision_decides", () => {
    storeAgent(session({ status: "Idle", revision: 5, updatedAt: "2026-11-23T10:00:01Z" }));
    storeAgent(session({ status: "Running", revision: 6, updatedAt: "2026-11-23T10:00:00Z" }));

    expect(agentsStore.get()["agent-1"].status).toBe("Running");
  });
});

describe("refreshAgents", () => {
  beforeEach(() => agentsStore.set({}));

  it("refresh_should_keep_idle_when_snapshot_requested_while_running_resolves_after_idle_event", async () => {
    storeAgent(session({ status: "Running", revision: 3 }));
    let release: () => void = () => undefined;
    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    const stale = session({ status: "Running", revision: 3 });
    const fetcher = connectFakeHost({});
    fetcher.mockImplementationOnce(async () => {
      await gate;
      return new Response(JSON.stringify([stale]), { status: 200, headers: { "Content-Type": "application/json" } });
    });

    const pending = refreshAgents();
    handleServerEvent({ type: "agent.updated", data: JSON.stringify(session({ status: "Idle", revision: 4 })) });
    release();
    await pending;

    expect(agentsStore.get()["agent-1"].status).toBe("Idle");
    expect(agentsStore.get()["agent-1"].revision).toBe(4);
  });

  it("refresh_should_replace_state_when_snapshot_has_higher_revision", async () => {
    storeAgent(session({ status: "Running", revision: 3 }));
    connectFakeHost({
      "GET /api/agents": { body: [session({ status: "Idle", revision: 4 })] }
    });

    await refreshAgents();

    expect(agentsStore.get()["agent-1"].status).toBe("Idle");
  });

  it("refresh_should_remove_session_when_missing_from_snapshot_and_revision_unchanged", async () => {
    storeAgent(session({ id: "gone", revision: 2 }));
    storeAgent(session({ id: "kept", revision: 1 }));
    connectFakeHost({
      "GET /api/agents": { body: [session({ id: "kept", revision: 1 })] }
    });

    await refreshAgents();

    expect(Object.keys(agentsStore.get())).toEqual(["kept"]);
  });

  it("refresh_should_drop_ghost_session_when_missing_from_snapshot_even_if_revision_changed_during_request", async () => {
    storeAgent(session({ id: "busy", status: "Running", revision: 2 }));
    let release: () => void = () => undefined;
    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    const fetcher = connectFakeHost({});
    fetcher.mockImplementationOnce(async () => {
      await gate;
      return new Response("[]", { status: 200, headers: { "Content-Type": "application/json" } });
    });

    const pending = refreshAgents();
    storeAgent(session({ id: "busy", status: "Idle", revision: 3 }));
    release();
    await pending;

    expect(agentsStore.get().busy).toBeUndefined();
  });

  it("refresh_should_keep_session_added_during_request", async () => {
    let release: () => void = () => undefined;
    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    const fetcher = connectFakeHost({});
    fetcher.mockImplementationOnce(async () => {
      await gate;
      return new Response("[]", { status: 200, headers: { "Content-Type": "application/json" } });
    });

    const pending = refreshAgents();
    storeAgent(session({ id: "fresh", status: "Starting", revision: 0 }));
    release();
    await pending;

    expect(agentsStore.get().fresh.status).toBe("Starting");
  });
});
