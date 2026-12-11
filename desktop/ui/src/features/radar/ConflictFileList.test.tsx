import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ConflictFileList } from "./ConflictFileList";

function listedPaths() {
  return within(screen.getByRole("list", { name: "Shared files" }))
    .getAllByRole("listitem")
    .map((item) => item.textContent);
}

describe("ConflictFileList", () => {
  it("lists_every_file_one_per_line_in_natural_order", () => {
    render(<ConflictFileList paths={["src/file-10.ts", "src/file-2.ts", "README.md", "src/file-1.ts"]} />);

    expect(listedPaths()).toEqual(["README.md", "src/file-1.ts", "src/file-2.ts", "src/file-10.ts"]);
    expect(screen.getByText("4 files")).toBeInTheDocument();
    expect(screen.getAllByRole("listitem")[1]).toHaveAttribute("title", "src/file-1.ts");
  });

  it("filters_files_by_search_and_counts_matches", () => {
    render(<ConflictFileList paths={["api/token.ts", "api/client.ts", "web/Token.tsx"]} />);

    fireEvent.change(screen.getByRole("searchbox", { name: "Search files" }), { target: { value: " token " } });

    expect(listedPaths()).toEqual(["api/token.ts", "web/Token.tsx"]);
    expect(screen.getByText("2 of 3 files")).toBeInTheDocument();
  });

  it("says_when_no_file_matches", () => {
    render(<ConflictFileList paths={["api/token.ts"]} />);

    fireEvent.change(screen.getByRole("searchbox", { name: "Search files" }), { target: { value: "missing" } });

    expect(screen.queryByRole("list", { name: "Shared files" })).not.toBeInTheDocument();
    expect(screen.getByText("No files match")).toBeInTheDocument();
    expect(screen.getByText("0 of 1 files")).toBeInTheDocument();
  });
});
