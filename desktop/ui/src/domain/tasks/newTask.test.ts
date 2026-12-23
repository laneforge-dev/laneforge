import { beforeEach, describe, expect, it } from "vitest";
import { initialTaskRepository, lastTaskRepositoryKey, rememberTaskRepository } from "./newTask";

describe("initialTaskRepository", () => {
  beforeEach(() => {
    localStorage.removeItem(lastTaskRepositoryKey);
  });

  it("prefers_the_requested_repository", () => {
    rememberTaskRepository("repo-2");

    expect(initialTaskRepository("repo-1", ["repo-1", "repo-2"])).toBe("repo-1");
  });

  it("falls_back_to_the_last_used_repository", () => {
    rememberTaskRepository("repo-2");

    expect(initialTaskRepository(null, ["repo-1", "repo-2"])).toBe("repo-2");
    expect(initialTaskRepository("gone", ["repo-1", "repo-2"])).toBe("repo-2");
  });

  it("ignores_a_last_used_repository_that_was_removed", () => {
    rememberTaskRepository("gone");

    expect(initialTaskRepository(null, ["repo-1", "repo-2"])).toBe("");
    expect(initialTaskRepository(null, ["repo-1"])).toBe("repo-1");
  });
});
