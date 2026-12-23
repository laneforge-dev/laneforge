import { act, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { shortcutsDialogStore } from "../../state/shortcutsDialog";
import { ShortcutsDialog } from "./ShortcutsDialog";

describe("ShortcutsDialog", () => {
  beforeEach(() => {
    shortcutsDialogStore.set(true);
  });

  afterEach(() => {
    shortcutsDialogStore.set(false);
  });

  it("lists_the_groups_in_one_column_with_the_g_sequences", () => {
    render(<ShortcutsDialog />);

    const goTo = screen.getByRole("region", { name: "Go to" });
    expect(within(goTo).getByText("Tasks").parentElement).toHaveTextContent(/Tasks\s*G\s*then\s*T/);
    expect(screen.getAllByText("Esc", { selector: "[data-slot=kbd]" }).at(-1)?.parentElement).toHaveTextContent(/^Escclose$/);
  });

  it("lists_each_shortcut_once_and_marks_page_specific_ones", () => {
    render(<ShortcutsDialog />);

    expect(screen.getAllByText("Show keyboard shortcuts")).toHaveLength(1);
    expect(screen.getByText("Show keyboard shortcuts").parentElement).toHaveTextContent(/\?\s*or\s*⌘\s*\//);
    expect(within(screen.getByRole("region", { name: "Home" })).getByText("on the Home page")).toBeInTheDocument();
    expect(within(screen.getByRole("region", { name: "Requests" })).getByText("Allow for session").parentElement).toHaveTextContent("⇧A");
    expect(within(screen.getByRole("region", { name: "Tasks" })).getByText("New task").parentElement).toHaveTextContent("C");
    expect(within(screen.getByRole("region", { name: "Tasks" })).getByText("Open the trash").parentElement).toHaveTextContent("X");
    expect(within(screen.getByRole("region", { name: "Task" })).getByText("Copy key and title").parentElement).toHaveTextContent("Y");
    expect(screen.getByText("Focus the search field of the page or dialog").parentElement).toHaveTextContent("⌘F");
    expect(within(screen.getByRole("region", { name: "Home" })).getByText("Filter lanes").parentElement).toHaveTextContent(/\/\s*or\s*⌘F/);
  });

  it("filters_closes_with_one_escape_and_keeps_the_filtered_list_while_it_fades_out", async () => {
    render(<ShortcutsDialog />);
    const input = screen.getByRole("textbox", { name: "Filter shortcuts" });

    await userEvent.type(input, "lane");
    expect(screen.queryByRole("region", { name: "Go to" })).not.toBeInTheDocument();
    expect(screen.getByRole("region", { name: "Create" })).toBeInTheDocument();

    await userEvent.keyboard("{Escape}");
    expect(shortcutsDialogStore.get()).toBe(false);
    expect(screen.queryByRole("region", { name: "Go to" })).not.toBeInTheDocument();

    act(() => shortcutsDialogStore.set(true));
    expect(await screen.findByRole("region", { name: "Go to" })).toBeInTheDocument();
    expect(screen.getByRole("textbox", { name: "Filter shortcuts" })).toHaveValue("");
  });

  it("shows_rows_as_plain_text_without_a_hover_highlight", () => {
    render(<ShortcutsDialog />);

    const row = screen.getByText("Allow once").parentElement!;
    expect(row.className).not.toMatch(/hover:/);
    expect(within(screen.getByRole("region", { name: "Requests" })).getByText("Deny").parentElement).toHaveTextContent("D");
  });

  it("says_when_nothing_matches", async () => {
    render(<ShortcutsDialog />);

    await userEvent.type(screen.getByRole("textbox", { name: "Filter shortcuts" }), "zzz");

    expect(screen.getByText("No shortcuts match “zzz”.")).toBeInTheDocument();
  });
});
