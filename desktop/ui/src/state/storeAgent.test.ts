import { beforeEach, describe, expect, it } from "vitest";
import { session } from "../test/fixtures";
import { storeAgent } from "./actions";
import { agentsStore } from "./stores";

describe("storeAgent", () => {
  beforeEach(() => agentsStore.set({}));

  it("store_should_keep_newer_state_when_older_snapshot_arrives_later", () => {
    storeAgent(session({ status: "Idle", updatedAt: "2026-11-23T10:00:05Z" }));
    storeAgent(session({ status: "Running", updatedAt: "2026-11-23T10:00:01Z" }));

    expect(agentsStore.get()["agent-1"].status).toBe("Idle");
  });

  it("store_should_replace_state_when_snapshot_is_newer", () => {
    storeAgent(session({ status: "Running", updatedAt: "2026-11-23T10:00:01Z" }));
    storeAgent(session({ status: "Idle", updatedAt: "2026-11-23T10:00:05Z" }));

    expect(agentsStore.get()["agent-1"].status).toBe("Idle");
  });
});
