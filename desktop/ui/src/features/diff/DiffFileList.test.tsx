import { fireEvent, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { changedFile } from "../../test/fixtures";
import { DiffFileList } from "./DiffFileList";

const files = [changedFile("src/new.ts", "Added"), changedFile("src/app.ts"), changedFile("src/old.ts", "Deleted")];

function fileNameElement(name: string): HTMLElement {
  return screen.getByText((_, element) => element?.hasAttribute("data-file-name") === true && element.textContent === name);
}

describe("DiffFileList", () => {
  it("render_should_group_files_by_folder", () => {
    render(<DiffFileList files={files} selected={null} overlapping={new Map()} onSelect={() => {}} />);

    const list = screen.getByRole("list", { name: "Changed files" });
    const buttons = within(list).getAllByRole("button");
    expect(buttons.map((button) => button.textContent)).toEqual(["src", "app.ts", "new.ts", "old.ts"]);
  });

  it("render_should_compress_single_child_folders_and_nest_others", () => {
    const nested = [changedFile("src/auth/session.ts"), changedFile("src/auth/token.ts"), changedFile("docs/api.md"), changedFile("README.md")];
    render(<DiffFileList files={nested} selected={null} overlapping={new Map()} onSelect={() => {}} />);

    const buttons = within(screen.getByRole("list", { name: "Changed files" })).getAllByRole("button");
    expect(buttons.map((button) => button.textContent)).toEqual(["docs", "api.md", "src/auth", "session.ts", "token.ts", "README.md"]);
  });

  it("folder_click_should_collapse_and_expand_its_files", () => {
    render(<DiffFileList files={files} selected={null} overlapping={new Map()} onSelect={() => {}} />);

    fireEvent.click(screen.getByRole("button", { name: "src" }));
    expect(screen.queryByRole("button", { name: /src\/app\.ts/ })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "src" })).toHaveAttribute("aria-expanded", "false");

    fireEvent.click(screen.getByRole("button", { name: "src" }));
    expect(screen.getByRole("button", { name: /src\/app\.ts/ })).toBeInTheDocument();
  });

  it("render_should_mark_only_selected_file_as_current", () => {
    render(<DiffFileList files={files} selected="src/app.ts" overlapping={new Map()} onSelect={() => {}} />);

    expect(screen.getByRole("button", { name: /src\/app\.ts/ })).toHaveAttribute("aria-current", "true");
    expect(screen.getByRole("button", { name: /src\/new\.ts/ })).not.toHaveAttribute("aria-current");
    expect(screen.getByRole("button", { name: /src\/old\.ts/ })).not.toHaveAttribute("aria-current");
  });

  it("render_should_color_new_files_green_and_mute_and_strike_deleted_files", () => {
    render(<DiffFileList files={files} selected={null} overlapping={new Map()} onSelect={() => {}} />);

    expect(fileNameElement("new.ts")).toHaveClass("text-good");
    expect(screen.getByText("A")).toHaveClass("text-good");
    expect(fileNameElement("old.ts")).toHaveClass("text-muted-foreground", "line-through");
    expect(screen.getByText("D")).toHaveClass("text-muted-foreground");
    expect(fileNameElement("app.ts")).not.toHaveClass("text-good", "text-warn");
    expect(screen.getByText("M")).toHaveClass("text-muted-foreground");
  });

  it("render_should_keep_the_extension_visible_and_show_the_path_while_the_name_is_cut", async () => {
    render(<DiffFileList files={[{ path: "checkout-confirmation-summary.tsx", changeKind: "Added", committed: true, uncommitted: false }]} selected={null} overlapping={new Map()} onSelect={() => {}} />);

    const name = fileNameElement("checkout-confirmation-summary.tsx");
    expect(name.firstElementChild).toHaveClass("truncate");
    expect(name.lastElementChild).toHaveTextContent(".tsx");
    expect(name.lastElementChild).toHaveClass("flex-none");
    await userEvent.hover(screen.getByRole("button", { name: /checkout-confirmation-summary\.tsx/ }));
    expect((await screen.findAllByText("checkout-confirmation-summary.tsx")).length).toBeGreaterThan(0);
  });

  it("render_should_keep_the_change_color_and_add_a_warning_icon_for_overlapping_files", async () => {
    const { container } = render(<DiffFileList files={files} selected={null} overlapping={new Map([["src/new.ts", ["Fix login", "Retry policy"]]])} onSelect={() => {}} />);

    expect(screen.getByText("A")).toHaveClass("text-good");
    await userEvent.hover(container.querySelector<HTMLElement>("[data-overlap-mark]")!);

    expect(await screen.findByRole("tooltip")).toHaveTextContent("Also changed in Fix login, Retry policy");
  });

  it("hover_should_explain_the_change_letter_and_line_counts", async () => {
    const { container } = render(<DiffFileList files={[{ ...changedFile("src/app.ts"), additions: 12, deletions: 4 }]} selected={null} overlapping={new Map()} onSelect={() => {}} />);

    await userEvent.hover(container.querySelector<HTMLElement>("[data-change-summary]")!);

    expect(await screen.findByRole("tooltip")).toHaveTextContent("Modified · 12 lines added, 4 lines removed");
  });

  it("render_should_announce_overlap_only_for_overlapping_files", () => {
    render(<DiffFileList files={files} selected={null} overlapping={new Map([["src/app.ts", ["Fix login"]]])} onSelect={() => {}} />);

    expect(screen.getByRole("button", { name: /src\/app\.ts, overlaps with another lane/ })).toBeInTheDocument();
    expect(document.querySelectorAll("[data-overlap-mark]")).toHaveLength(1);
  });

  it("click_should_select_file_path", () => {
    const onSelect = vi.fn();
    render(<DiffFileList files={files} selected="src/new.ts" overlapping={new Map()} onSelect={onSelect} />);

    fireEvent.click(screen.getByRole("button", { name: /src\/old\.ts/ }));

    expect(onSelect).toHaveBeenCalledExactlyOnceWith("src/old.ts");
  });
});

describe("DiffFileList search", () => {
  const nested = [
    changedFile("src/auth/session.ts"),
    changedFile("src/auth/token.ts", "Added"),
    changedFile("docs/api.md")
  ];

  it("typing_should_filter_files_and_open_their_folders", () => {
    render(<DiffFileList files={nested} selected={null} overlapping={new Map()} onSelect={() => {}} />);

    fireEvent.click(screen.getByRole("button", { name: "src/auth" }));
    fireEvent.change(screen.getByLabelText("Search files"), { target: { value: "tok" } });

    const buttons = within(screen.getByRole("list", { name: "Changed files" })).getAllByRole("button");
    expect(buttons.map((button) => button.textContent)).toEqual(["src/auth", "token.ts"]);
    expect(screen.getByText("tok", { selector: "mark" })).toBeInTheDocument();
  });

  it("no_match_should_show_hint_instead_of_list", () => {
    render(<DiffFileList files={nested} selected={null} overlapping={new Map()} onSelect={() => {}} />);

    fireEvent.change(screen.getByLabelText("Search files"), { target: { value: "zzz" } });

    expect(screen.queryByRole("list", { name: "Changed files" })).not.toBeInTheDocument();
    expect(screen.getByText("No files match “zzz”.")).toBeInTheDocument();
  });
});
