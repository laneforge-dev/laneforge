import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { describe, expect, it } from "vitest";
import { emptyTaskFilter, type TaskFilter } from "../../domain/tasks/taskFilter";
import { TaskFilterBar } from "./TaskFilterBar";

const labels = [
  { name: "auth", color: "#9b7be0" },
  { name: "ui", color: "#4aa3df" }
];

let latest: TaskFilter = emptyTaskFilter;

function Bar({ initial }: { initial: TaskFilter }) {
  const [filter, setFilter] = useState(initial);
  latest = filter;
  return (
    <TaskFilterBar
      filter={filter}
      onChange={(next) => {
        latest = next;
        setFilter(next);
      }}
      repositories={null}
      labels={labels}
      onArchive={() => {}}
      onTrash={() => {}}
    />
  );
}

describe("TaskFilterBar", () => {
  it("clears_labels_from_the_label_menu_and_keeps_the_priority", async () => {
    render(<Bar initial={{ ...emptyTaskFilter, labels: ["auth", "ui"], priorities: ["high"] }} />);

    await userEvent.click(screen.getByRole("button", { name: "2 labels" }));
    await userEvent.click(await screen.findByRole("menuitem", { name: "Clear filter" }));

    await waitFor(() => expect(latest.labels).toEqual([]));
    expect(latest.priorities).toEqual(["high"]);
  });

  it("offers_clear_filter_in_the_priority_menu_only_when_a_priority_is_set", async () => {
    render(<Bar initial={emptyTaskFilter} />);

    await userEvent.click(screen.getByRole("button", { name: "Priority" }));

    expect(await screen.findByRole("menuitem", { name: "Clear filter" })).toHaveAttribute("aria-disabled", "true");
  });

  it("clear_filters_resets_every_category_and_keeps_the_search", async () => {
    render(<Bar initial={{ ...emptyTaskFilter, repositoryId: "repo-1", priorities: ["urgent"], onlyNeedsYou: true, search: "token" }} />);
    const clear = screen.getByRole("button", { name: "Clear filters" });

    await userEvent.click(clear);

    expect(latest).toEqual({ ...emptyTaskFilter, repositoryId: "repo-1", search: "token" });
    expect(clear).toHaveAttribute("aria-disabled", "true");
  });

  it("clear_filters_is_disabled_when_only_the_search_is_set", () => {
    render(<Bar initial={{ ...emptyTaskFilter, search: "token" }} />);

    expect(screen.getByRole("button", { name: "Clear filters" })).toHaveAttribute("aria-disabled", "true");
  });
});
