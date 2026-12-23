import { describe, expect, it } from "vitest";
import { checklistIndexAtLine, countChecklist, isChecklistItemChecked, setChecklistItem } from "./checklist";

describe("checklist", () => {
  it("counts items the way the backend does", () => {
    const text = ["- [ ] one", "* [x] two", "+ [X] three", "\t- [ ] indented", "- [ ]", "- [ ]   ", "-  [ ] wide", "- [ ]no space"].join("\n");

    expect(countChecklist(text)).toEqual({ done: 2, total: 4 });
  });

  it("skips items inside fenced code blocks", () => {
    const text = ["- [ ] real", "```md", "- [ ] example", "```", "~~~~", "- [x] tilde", "```", "~~~~", "- [x] after"].join("\n");

    expect(countChecklist(text)).toEqual({ done: 1, total: 2 });
    expect(checklistIndexAtLine(text, 9)).toBe(1);
    expect(checklistIndexAtLine(text, 3)).toBe(-1);
  });

  it("toggles the item with the given index only", () => {
    const text = ["```", "- [ ] example", "```", "- [ ] first", "- [ ] second"].join("\n");

    const toggled = setChecklistItem(text, 1, true);

    expect(toggled).toBe(["```", "- [ ] example", "```", "- [ ] first", "- [x] second"].join("\n"));
    expect(isChecklistItemChecked(toggled, 1)).toBe(true);
    expect(isChecklistItemChecked(toggled, 0)).toBe(false);
  });
});
