import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { changedFile } from "../../test/fixtures";
import { DiffFileList } from "./DiffFileList";

const files = [changedFile("src/new.ts", "Added"), changedFile("src/app.ts"), changedFile("src/old.ts", "Deleted")];

describe("DiffFileList", () => {
  it("render_should_group_files_by_folder_with_change_letters", () => {
    render(<DiffFileList files={files} selected={null} overlapping={new Set()} onSelect={() => {}} />);

    const list = screen.getByRole("list", { name: "Changed files" });
    const buttons = within(list).getAllByRole("button");
    expect(buttons.map((button) => button.textContent)).toEqual(["src", "app.tsM", "new.tsA", "old.tsD"]);
  });

  it("render_should_compress_single_child_folders_and_nest_others", () => {
    const nested = [changedFile("src/auth/session.ts"), changedFile("src/auth/token.ts"), changedFile("docs/api.md"), changedFile("README.md")];
    render(<DiffFileList files={nested} selected={null} overlapping={new Set()} onSelect={() => {}} />);

    const buttons = within(screen.getByRole("list", { name: "Changed files" })).getAllByRole("button");
    expect(buttons.map((button) => button.textContent)).toEqual(["docs", "api.mdM", "src/auth", "session.tsM", "token.tsM", "README.mdM"]);
  });

  it("folder_click_should_collapse_and_expand_its_files", () => {
    render(<DiffFileList files={files} selected={null} overlapping={new Set()} onSelect={() => {}} />);

    fireEvent.click(screen.getByRole("button", { name: "src" }));
    expect(screen.queryByRole("button", { name: /src\/app\.ts/ })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "src" })).toHaveAttribute("aria-expanded", "false");

    fireEvent.click(screen.getByRole("button", { name: "src" }));
    expect(screen.getByRole("button", { name: /src\/app\.ts/ })).toBeInTheDocument();
  });

  it("render_should_mark_only_selected_file_as_current", () => {
    render(<DiffFileList files={files} selected="src/app.ts" overlapping={new Set()} onSelect={() => {}} />);

    expect(screen.getByRole("button", { name: /src\/app\.ts/ })).toHaveAttribute("aria-current", "true");
    expect(screen.getByRole("button", { name: /src\/new\.ts/ })).not.toHaveAttribute("aria-current");
    expect(screen.getByRole("button", { name: /src\/old\.ts/ })).not.toHaveAttribute("aria-current");
  });

  it("render_should_color_new_files_green_and_deleted_files_red_and_struck_through", () => {
    render(<DiffFileList files={files} selected={null} overlapping={new Set()} onSelect={() => {}} />);

    expect(screen.getByText("new.ts")).toHaveClass("text-good");
    expect(screen.getByText("A")).toHaveClass("text-good");
    expect(screen.getByText("old.ts")).toHaveClass("text-warn", "line-through");
    expect(screen.getByText("D")).toHaveClass("text-warn");
    expect(screen.getByText("app.ts")).not.toHaveClass("text-good", "text-warn");
    expect(screen.getByText("M")).toHaveClass("text-muted-foreground");
  });

  it("render_should_keep_the_change_color_and_add_a_warning_icon_for_overlapping_files", () => {
    render(<DiffFileList files={files} selected={null} overlapping={new Set(["src/new.ts"])} onSelect={() => {}} />);

    expect(screen.getByText("A")).toHaveClass("text-good");
    expect(screen.getByTitle("Overlaps with another lane")).toBeInTheDocument();
  });

  it("render_should_announce_overlap_only_for_overlapping_files", () => {
    render(<DiffFileList files={files} selected={null} overlapping={new Set(["src/app.ts"])} onSelect={() => {}} />);

    expect(screen.getByRole("button", { name: /src\/app\.ts, overlaps with another lane/ })).toBeInTheDocument();
    expect(screen.getAllByText(/overlaps with another lane/)).toHaveLength(1);
  });

  it("click_should_select_file_path", () => {
    const onSelect = vi.fn();
    render(<DiffFileList files={files} selected="src/new.ts" overlapping={new Set()} onSelect={onSelect} />);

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
    render(<DiffFileList files={nested} selected={null} overlapping={new Set()} onSelect={() => {}} />);

    fireEvent.click(screen.getByRole("button", { name: "src/auth" }));
    fireEvent.change(screen.getByLabelText("Search files"), { target: { value: "tok" } });

    const buttons = within(screen.getByRole("list", { name: "Changed files" })).getAllByRole("button");
    expect(buttons.map((button) => button.textContent)).toEqual(["src/auth", "token.tsA"]);
    expect(screen.getByText("tok", { selector: "mark" })).toBeInTheDocument();
  });

  it("no_match_should_show_hint_instead_of_list", () => {
    render(<DiffFileList files={nested} selected={null} overlapping={new Set()} onSelect={() => {}} />);

    fireEvent.change(screen.getByLabelText("Search files"), { target: { value: "zzz" } });

    expect(screen.queryByRole("list", { name: "Changed files" })).not.toBeInTheDocument();
    expect(screen.getByText("No files match “zzz”.")).toBeInTheDocument();
  });
});
