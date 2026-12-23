import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { LaneCommitList } from "./LaneCommitList";

describe("LaneCommitList", () => {
  it("collapses_and_expands_the_commits", () => {
    render(
      <LaneCommitList
        repositoryId="repo-1"
        laneId="lane-1"
        history={{ repositoryId: "repo-1", laneId: "lane-1", commits: [{ sha: "a".repeat(40), subject: "Add login", author: "Ada", committedAt: "2026-12-01T00:00:00Z", files: [] }], uncommitted: [], stashes: [], hasMoreCommits: false }}
      />
    );

    const toggle = screen.getByRole("button", { name: /Commits/ });
    expect(toggle).toHaveAttribute("aria-expanded", "true");
    expect(screen.getByRole("list", { name: "Commits" })).toBeVisible();

    fireEvent.click(toggle);

    expect(toggle).toHaveAttribute("aria-expanded", "false");
    expect(screen.queryByRole("list", { name: "Commits" })).not.toBeInTheDocument();
  });

  it("shows_that_more_commits_exist_than_the_list_holds", () => {
    const commits = Array.from({ length: 50 }, (_, index) => ({ sha: String(index).padStart(40, "0"), subject: `Commit ${index}`, author: "Ada", committedAt: "2026-12-01T00:00:00Z", files: [] }));
    const history = { repositoryId: "repo-1", laneId: "lane-1", commits, uncommitted: [], stashes: [], hasMoreCommits: true };
    const { rerender } = render(<LaneCommitList repositoryId="repo-1" laneId="lane-1" history={history} />);

    expect(screen.getByRole("button", { name: /50\+$/ })).toBeInTheDocument();
    expect(screen.getByText("Only the latest 50 commits are shown.")).toBeInTheDocument();

    rerender(<LaneCommitList repositoryId="repo-1" laneId="lane-1" history={{ ...history, hasMoreCommits: false }} />);

    expect(screen.getByRole("button", { name: /50$/ })).toBeInTheDocument();
    expect(screen.queryByText(/Only the latest/)).not.toBeInTheDocument();
  });
});
