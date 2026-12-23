import { describe, expect, it } from "vitest";
import { checklistIndexAtLine, countChecklist, isChecklistItemChecked, setChecklistItem } from "./checklist";
import { attachmentIdOf, attachmentMarkdown, listAttachments, renderableMarkdown } from "./taskAttachments";
import { task, taskLabel } from "./taskFixtures";
import { branchNameProblem, isValidPrefix, normalizePrefix, suggestedBranchName, suggestedPrefix } from "./taskInput";
import { emptyTaskFilter, filterTasks } from "./taskFilter";

function taskFilterFixture() {
  const tasks = [
    task({ id: "auth", key: "API-2", priority: "urgent", labels: [taskLabel({ name: "auth" })] }),
    task({ id: "web", repositoryId: "repo-2", key: "WEB-1", title: "Checkout", needsYou: true }),
    task({ id: "plain", key: "API-3", title: "Docs" })
  ];
  return { tasks, filter: emptyTaskFilter };
}

describe("branchNameProblem", () => {
  it.each(["fix/oauth-refresh", "feature/API-12", "lf/retry_policy", "v2.0"])("accepts_%s", (name) => {
    expect(branchNameProblem(name)).toBeNull();
  });

  it.each(["has space", "a..b", "end/", "/start", "x.lock", "a@{b", "a~1", "a:b", "-dash", "a//b", ".hidden", "@"])("rejects_%s", (name) => {
    expect(branchNameProblem(name)).toBe("invalid");
  });

  it("empty_name_is_required", () => {
    expect(branchNameProblem("  ")).toBe("empty");
  });
});

describe("task prefix", () => {
  it("normalizes_and_validates", () => {
    expect(normalizePrefix(" api ")).toBe("API");
    expect(isValidPrefix("API")).toBe(true);
    expect(isValidPrefix("A")).toBe(false);
    expect(isValidPrefix("TOOLONG")).toBe(false);
    expect(isValidPrefix("WEB-1")).toBe(false);
  });

  it("suggests_a_prefix_from_the_repository_name", () => {
    expect(suggestedPrefix("website")).toBe("WEB");
    expect(suggestedPrefix("api-gateway")).toBe("AG");
    expect(suggestedPrefix("myCoolApp")).toBe("MCA");
    expect(suggestedPrefix("one two three four five six seven")).toBe("OTTFFS");
    expect(suggestedPrefix("go")).toBe("GO");
    expect(suggestedPrefix("x")).toBe("");
    expect(suggestedPrefix("---")).toBe("");
  });
});

describe("checklist", () => {
  const text = "Intro\n- [x] one\n- [ ] two\n  - [X] nested\nplain - [ ] not an item";

  it("counts_items", () => {
    expect(countChecklist(text)).toEqual({ done: 2, total: 3 });
  });

  it("sets_an_item_by_index", () => {
    expect(setChecklistItem(text, 1, true)).toContain("- [x] two");
    expect(setChecklistItem(text, 2, false)).toContain("  - [ ] nested");
    expect(setChecklistItem(text, 9, true)).toBe(text);
  });

  it("reads_an_item_state", () => {
    expect(isChecklistItemChecked(text, 0)).toBe(true);
    expect(isChecklistItemChecked(text, 1)).toBe(false);
  });

  it("maps_a_source_line_to_its_item_index", () => {
    expect(checklistIndexAtLine(text, 2)).toBe(0);
    expect(checklistIndexAtLine(text, 4)).toBe(2);
    expect(checklistIndexAtLine(text, 1)).toBe(-1);
    expect(checklistIndexAtLine(text, 5)).toBe(-1);
    expect(checklistIndexAtLine(text, 99)).toBe(-1);
  });
});

describe("attachments", () => {
  it("writes_and_lists_references", () => {
    const text = `${attachmentMarkdown({ id: "a1", name: "shot.png", image: true })}\n${attachmentMarkdown({ id: "a2", name: "trace.log", image: false })}`;

    expect(text).toBe("![shot.png](attachment:a1)\n[trace.log](attachment:a2)");
    expect(listAttachments(text)).toEqual([
      { id: "a1", name: "shot.png", image: true },
      { id: "a2", name: "trace.log", image: false }
    ]);
  });

  it("rewrites_references_to_safe_fragments", () => {
    const rendered = renderableMarkdown("![shot](attachment:a1)");
    expect(rendered).toBe("![shot](#attachment:a1)");
    expect(attachmentIdOf("#attachment:a1")).toBe("a1");
    expect(attachmentIdOf("https://example.com")).toBeNull();
  });
});

describe("filterTasks", () => {
  const { tasks, filter } = taskFilterFixture();

  it("filters_by_repository_label_priority_search_and_needs_you", () => {
    expect(filterTasks(tasks, { ...filter, repositoryId: "repo-2" }).map((task) => task.id)).toEqual(["web"]);
    expect(filterTasks(tasks, { ...filter, labels: ["auth"] }).map((task) => task.id)).toEqual(["auth"]);
    expect(filterTasks(tasks, { ...filter, priorities: ["urgent"] }).map((task) => task.id)).toEqual(["auth"]);
    expect(filterTasks(tasks, { ...filter, search: "api-2" }).map((task) => task.id)).toEqual(["auth"]);
    expect(filterTasks(tasks, { ...filter, onlyNeedsYou: true }).map((task) => task.id)).toEqual(["web"]);
  });

  it("suggests a branch from the key and a title slug", () => {
    expect(suggestedBranchName("API-12", "Fix: Café crash on löading!")).toBe("api-12-fix-cafe-crash-on-loading");
    expect(suggestedBranchName("API-3", "   ")).toBe("api-3");
    expect(suggestedBranchName("API-4", "a".repeat(80)).length).toBeLessThanOrEqual(55);
  });
});
