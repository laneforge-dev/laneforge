import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { ChecklistProgress, LabelChip, PriorityIcon, TaskStatusIcon, issueHint, needsYouReason } from "./taskParts";

describe("taskParts", () => {
  it("explains_the_priority_icon_in_a_tooltip", async () => {
    render(<PriorityIcon priority="urgent" hint />);

    await userEvent.hover(screen.getByRole("img", { name: "Urgent" }));

    expect(await screen.findByRole("tooltip")).toHaveTextContent("Priority: Urgent");
  });

  it("explains_the_status_icon_in_a_tooltip", async () => {
    render(<TaskStatusIcon status="in-progress" hint />);

    await userEvent.hover(screen.getByRole("img", { name: "In progress" }));

    expect(await screen.findByRole("tooltip")).toHaveTextContent("Status: In progress");
  });

  it("shows_no_tooltip_without_the_hint_flag", () => {
    const { container } = render(<PriorityIcon priority="high" />);

    expect(container.querySelector("[data-slot=tooltip-trigger]")).toBeNull();
  });

  it("explains_checklist_progress_in_words", async () => {
    const { container } = render(<ChecklistProgress done={2} total={5} />);

    await userEvent.hover(container.querySelector<HTMLElement>("[data-checklist-progress]")!);

    expect(await screen.findByRole("tooltip")).toHaveTextContent("2 of 5 checklist items done");
  });

  it("outlines_the_label_dot_and_keeps_the_full_name_reachable", () => {
    const { container } = render(<LabelChip label={{ name: "a label with 21 chars", color: "#000000" }} />);

    expect(container.querySelector("i")).toHaveClass("ring-1");
    expect(screen.getByText("a label with 21 chars")).toHaveClass("truncate");
    expect(screen.getByTitle("a label with 21 chars")).toBeInTheDocument();
  });

  it("names_the_github_repository_of_an_issue", () => {
    expect(issueHint({ number: 123, url: "https://github.com/acme/api/issues/123" })).toBe("GitHub issue #123 · acme/api");
    expect(issueHint({ number: 7, url: "https://example.com/7" })).toBe("GitHub issue #7");
  });

  it("names_the_waiting_lanes_as_the_reason_a_task_needs_you", () => {
    expect(needsYouReason([{ name: "OAuth refresh", status: "waiting" }, { name: "Retry", status: "running" }])).toBe("A linked lane needs you: OAuth refresh");
    expect(needsYouReason([])).toBe("A linked lane needs your answer or approval");
  });
});
