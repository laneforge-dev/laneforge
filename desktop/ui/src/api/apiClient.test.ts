import { describe, expect, it, vi } from "vitest";
import { ApiClient } from "./apiClient";
import { ApiError } from "./apiError";

describe("ApiClient", () => {
  it("request_should_send_bearer_token_and_json_body", async () => {
    const fetcher = vi.fn(async () => new Response(JSON.stringify({ id: "r1" }), { status: 201 }));
    const client = new ApiClient({ port: 5123, token: "secret" }, fetcher as unknown as typeof fetch);

    await client.registerRepository({ path: "/repo" });

    expect(fetcher).toHaveBeenCalledWith("http://127.0.0.1:5123/api/repos", {
      method: "POST",
      headers: { Authorization: "Bearer secret", "Content-Type": "application/json" },
      body: JSON.stringify({ path: "/repo" })
    });
  });

  it("get_should_share_one_request_while_the_same_read_is_in_flight", async () => {
    const fetcher = vi.fn(async () => new Response(JSON.stringify({ theme: "dark" }), { status: 200 }));
    const client = new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch);

    const [first, second] = await Promise.all([client.getSettings(), client.getSettings()]);
    await client.getSettings();

    expect(first).toBe(second);
    expect(fetcher).toHaveBeenCalledTimes(2);
  });

  it("request_should_throw_api_error_with_code_and_fields_when_host_rejects", async () => {
    const problem = {
      title: "Validation failed",
      detail: "Some fields are invalid. Fix them, then try again.",
      errorCode: "Validation.Failed",
      errors: { Prompt: ["Prompt is required."] },
      fieldErrors: [{ field: "Prompt", code: "Validation.PromptEmpty", text: "Prompt is required.", values: {} }],
      values: { field: "Prompt" }
    };
    const fetcher = vi.fn(async () => new Response(JSON.stringify(problem), { status: 400 }));
    const client = new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch);

    const error = await client.startAgent({ agentId: "claude-code", laneId: "l1", prompt: "" }).catch((e) => e);

    expect(error).toBeInstanceOf(ApiError);
    expect(error.status).toBe(400);
    expect(error.errorCode).toBe("Validation.Failed");
    expect(error.fieldError("prompt")).toBe("Prompt is required.");
    expect(error.fields[0].code).toBe("Validation.PromptEmpty");
    expect(error.values).toEqual({ field: "Prompt" });
  });

  it("request_should_return_undefined_when_response_is_no_content", async () => {
    const fetcher = vi.fn(async () => new Response(null, { status: 204 }));
    const client = new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch);

    await expect(client.removeRepository("r1")).resolves.toBeUndefined();
  });

  it("lane_routes_should_encode_the_file_path", async () => {
    const fetcher = vi.fn(async () => new Response("{}", { status: 200 }));
    const client = new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch);

    await client.getLaneFile("r1", "l1", "src/a b.ts");

    expect((fetcher.mock.calls[0] as unknown[])[0]).toBe("http://127.0.0.1:1/api/repos/r1/lanes/l1/file?path=src%2Fa%20b.ts");
  });

  it("revision_file_routes_should_use_commits_or_stashes_segment", async () => {
    const fetcher = vi.fn(async () => new Response("{}", { status: 200 }));
    const client = new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch);

    await client.getLaneRevisionFile("r1", "l1", "commit", "a".repeat(40), "src/a.ts");
    await client.getLaneRevisionFile("r1", "l1", "stash", "b".repeat(40), "src/a.ts");

    const urls = fetcher.mock.calls.map((call) => (call as unknown[])[0]);
    expect(urls).toEqual([
      `http://127.0.0.1:1/api/repos/r1/lanes/l1/commits/${"a".repeat(40)}/file?path=src%2Fa.ts`,
      `http://127.0.0.1:1/api/repos/r1/lanes/l1/stashes/${"b".repeat(40)}/file?path=src%2Fa.ts`
    ]);
  });

  it("new_routes_should_target_backend_endpoints", async () => {
    const fetcher = vi.fn(async () => new Response("{}", { status: 200 }));
    const client = new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch);

    await client.archiveAgent("a1");
    await client.unarchiveAgent("a1");
    await client.markAgentRead("a1");
    await client.getRepositoryBranches("r1");
    await client.getPendingInputs();
    await client.getPendingInputs({ state: "resolved", limit: 5 });
    await client.getPendingInputs({ laneId: "l1" });
    await client.getLaneTokens({ from: "f", agent: "codex" });
    await client.getLaneTokens({ from: "f", to: "t", repositoryId: "r1" });
    await client.getAgents();
    await client.getAgents({ after: "c1", take: 50, includeArchived: true, laneId: "l1" });
    await client.getAgentCatalog();
    await client.checkAgent("codex");
    await client.installAgentHooks("claude-code");
    await client.removeAgentHooks("claude-code");
    await client.refreshUsageLimits("codex");
    await client.pullLane("r1", "l1");
    await client.updateLaneFromBase("r1", "l1");
    await client.getSessionImportDetails({ agentId: "codex", externalSessionId: "x/1" });

    const calls = fetcher.mock.calls.map((call) => {
      const [url, init] = call as unknown as [string, RequestInit];
      return `${init.method} ${url.replace("http://127.0.0.1:1", "")}`;
    });
    expect(calls).toEqual([
      "POST /api/agents/a1/archive",
      "POST /api/agents/a1/unarchive",
      "POST /api/agents/a1/read",
      "GET /api/repos/r1/branches",
      "GET /api/pending-inputs",
      "GET /api/pending-inputs?state=resolved&limit=5",
      "GET /api/pending-inputs?laneId=l1",
      "GET /api/costs/lanes?from=f&agent=codex",
      "GET /api/costs/lanes?from=f&to=t&repositoryId=r1",
      "GET /api/agents",
      "GET /api/agents?after=c1&take=50&includeArchived=true&laneId=l1",
      "GET /api/agent-catalog",
      "POST /api/agent-catalog/codex/check",
      "POST /api/agent-catalog/claude-code/hooks",
      "DELETE /api/agent-catalog/claude-code/hooks",
      "POST /api/usage-limits/refresh?agentId=codex",
      "POST /api/repos/r1/lanes/l1/git/pull",
      "POST /api/repos/r1/lanes/l1/git/update",
      "GET /api/session-imports/codex/x%2F1"
    ]);
  });

  it("start_agent_should_send_the_lane_id_and_omit_the_agent_when_not_chosen", async () => {
    const fetcher = vi.fn(async () => new Response("{}", { status: 201 }));
    const client = new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch);

    await client.startAgent({ laneId: "l1", prompt: "p" });

    const [, init] = fetcher.mock.calls[0] as unknown as [string, RequestInit];
    expect(JSON.parse(init.body as string)).toEqual({ laneId: "l1", prompt: "p" });
  });

  it("attachment_routes_should_upload_raw_bytes_and_send_ids_with_messages", async () => {
    const fetcher = vi.fn(async () => new Response(JSON.stringify({ id: "a1" }), { status: 201 }));
    const client = new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch);
    const file = new File(["png"], "screen shot.png", { type: "image/png" });

    await client.uploadAttachment(file);
    await client.sendMessage("s1", "Look", ["a1"]);
    await client.sendMessage("s1", "Plain");

    const calls = fetcher.mock.calls as unknown as [string, RequestInit][];
    expect(calls[0][0]).toBe("http://127.0.0.1:1/api/attachments?name=screen%20shot.png");
    expect(calls[0][1]).toEqual({ method: "POST", headers: { Authorization: "Bearer t", "Content-Type": "image/png" }, body: file });
    expect(JSON.parse(calls[1][1].body as string)).toEqual({ prompt: "Look", attachmentIds: ["a1"] });
    expect(JSON.parse(calls[2][1].body as string)).toEqual({ prompt: "Plain" });
  });

  it("event_tail_routes_should_read_the_latest_page_without_before_and_older_pages_with_before", async () => {
    const fetcher = vi.fn(async () => new Response("[]", { status: 200 }));
    const client = new ApiClient({ port: 1, token: "t" }, fetcher as unknown as typeof fetch);

    await client.getAgentEventTail("a1", 40);
    await client.getAgentEventsBefore("a1", 120, 40);

    const urls = fetcher.mock.calls.map((call) => (call as unknown[])[0]);
    expect(urls).toEqual([
      "http://127.0.0.1:1/api/agents/a1/events?limit=40",
      "http://127.0.0.1:1/api/agents/a1/events?before=120&limit=40"
    ]);
  });
});
