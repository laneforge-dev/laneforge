import type { LaneHistory } from "../../api/types/radar";
import { Eyebrow } from "../../components/Eyebrow";
import { navigate } from "../../router/useRoute";

interface LaneCommitListProps {
  repositoryId: string;
  laneId: string;
  history: LaneHistory | null;
}

export function LaneCommitList({ repositoryId, laneId, history }: LaneCommitListProps) {
  if (!history || (history.commits.length === 0 && history.stashes.length === 0)) {
    return null;
  }

  const entries = [
    ...history.commits.map((commit) => ({ kind: "commit" as const, sha: commit.sha, label: commit.subject })),
    ...history.stashes.map((stash) => ({ kind: "stash" as const, sha: stash.sha, label: stash.message }))
  ];

  return (
    <div className="mt-5 grid gap-1">
      <Eyebrow className="mb-1">Commits</Eyebrow>
      <ul className="m-0 grid list-none gap-0.5 p-0" aria-label="Commits">
        {entries.map((entry) => (
          <li key={`${entry.kind}:${entry.sha}`}>
            <button
              type="button"
              title={entry.label}
              onClick={() => navigate({ name: "revision", repositoryId, laneId, kind: entry.kind, sha: entry.sha, path: null })}
              className="flex w-full min-w-0 cursor-pointer gap-2 rounded-[6px] p-2 text-left text-muted-foreground hover:bg-raised hover:text-text"
            >
              <code className="flex-none text-xs">{entry.kind === "stash" ? "stash" : entry.sha.slice(0, 7)}</code>
              <span className="min-w-0 truncate">{entry.label}</span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
