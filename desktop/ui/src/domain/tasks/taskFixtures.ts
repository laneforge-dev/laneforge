import type { GitHubIssue, TaskContract, TaskLabel } from "../../api/types/tasks";

export function taskLabel(overrides: Partial<TaskLabel> = {}): TaskLabel {
  return { id: "label-backend", name: "backend", color: "#5b8def", ...overrides };
}

export function task(overrides: Partial<TaskContract> = {}): TaskContract {
  return {
    id: "task-1",
    repositoryId: "repo-1",
    number: 1,
    key: "API-1",
    title: "Fix OAuth token refresh after provider timeouts",
    description: "",
    status: "backlog",
    priority: "none",
    rank: "V",
    revision: 1,
    labels: [],
    laneIds: [],
    checklist: { done: 0, total: 0 },
    attachments: [],
    needsYou: false,
    issue: null,
    createdBy: null,
    updatedBy: null,
    createdAt: "2026-12-18T09:00:00Z",
    updatedAt: "2026-12-18T09:00:00Z",
    statusChangedAt: "2026-12-18T09:00:00Z",
    archivedAt: null,
    deletedAt: null,
    ...overrides
  };
}

export function gitHubIssue(overrides: Partial<GitHubIssue> = {}): GitHubIssue {
  return { number: 118, nodeId: "I_118", title: "Rotate the token signing keys", url: "https://github.com/acme/api/issues/118", labels: ["security"], imported: false, ...overrides };
}

export function boardTasks(): TaskContract[] {
  const backend = taskLabel();
  const auth = taskLabel({ id: "label-auth", name: "auth", color: "#9b7be0" });
  const ui = taskLabel({ id: "label-ui", name: "ui", color: "#3fa37a" });
  return [
    task({ id: "task-15", number: 15, key: "API-15", title: "Rate limit per API key", status: "backlog", priority: "medium", rank: "a", labels: [backend], createdBy: { sessionId: "session-2", agent: "codex", laneName: "OAuth refresh" } }),
    task({ id: "task-16", number: 16, key: "API-16", title: "Document the retry headers", status: "backlog", rank: "b" }),
    task({ id: "task-13", number: 13, key: "API-13", title: "Rotate the token signing keys", status: "todo", priority: "high", rank: "a", issue: { number: 118, url: "https://github.com/acme/api/issues/118" } }),
    task({ id: "task-6", repositoryId: "repo-2", number: 6, key: "WEB-6", title: "Review the checkout copy", status: "todo", priority: "medium", rank: "b", checklist: { done: 0, total: 4 } }),
    task({
      id: "task-12",
      number: 12,
      key: "API-12",
      title: "Fix OAuth token refresh after provider timeouts",
      status: "in-progress",
      priority: "urgent",
      rank: "a",
      labels: [auth],
      laneIds: ["lane-oauth"],
      checklist: { done: 2, total: 5 },
      needsYou: true,
      issue: { number: 131, url: "https://github.com/acme/api/issues/131" },
      description: "Refresh fails when the identity provider times out.\n\n## Acceptance\n\n- [x] Normalize token expiry to UTC\n- [x] Retry the refresh once on timeout\n- [ ] Integration test against the provider stub\n- [ ] Show a clear error after the retry\n- [ ] Update the retry docs",
      updatedBy: { sessionId: "session-1", agent: "codex", laneName: "OAuth refresh" }
    }),
    task({ id: "task-5", repositoryId: "repo-2", number: 5, key: "WEB-5", title: "Checkout redesign", status: "in-progress", priority: "high", rank: "b", labels: [ui], checklist: { done: 3, total: 6 } }),
    task({ id: "task-11", number: 11, key: "API-11", title: "Schema v2 migration", status: "review", priority: "medium", rank: "a", labels: [backend], checklist: { done: 4, total: 4 } }),
    task({ id: "task-10", number: 10, key: "API-10", title: "Token bucket rate limiter", status: "done", rank: "a" })
  ];
}
