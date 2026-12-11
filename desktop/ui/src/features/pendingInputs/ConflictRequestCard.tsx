import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { navigate } from "../../router/useRoute";
import type { WorkspaceConflict } from "./workspaceConflicts";

interface ConflictRequestCardProps {
  conflict: WorkspaceConflict;
}

export function ConflictRequestCard({ conflict }: ConflictRequestCardProps) {
  const [first, second] = conflict.lanes;
  const count = conflict.paths.length;
  return (
    <article className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-2 rounded-[var(--r-md)] border border-line bg-surface p-4">
      <div className="flex items-center justify-between gap-5">
        <Badge variant={conflict.highRisk ? "destructive" : "default"} className="uppercase">
          {conflict.highRisk ? "High-risk conflict" : "Conflict"}
        </Badge>
        <small className="text-muted-foreground">{conflict.repositoryName}</small>
      </div>
      <h3 className="[overflow-wrap:anywhere]">
        {first.name} and {second.name} change the same {count === 1 ? "file" : "files"}
      </h3>
      <p className="text-muted-foreground">
        {first.name} ↔ {second.name} · {count} shared {count === 1 ? "file" : "files"}
      </p>
      {conflict.summary && <p className="text-muted-foreground">{conflict.summary}</p>}
      <ul className="m-0 flex list-none flex-wrap gap-2 p-0">
        {conflict.paths.slice(0, 6).map((path) => (
          <li key={path}>
            <code className="inline-block rounded-[6px] border border-line bg-raised px-2 py-[3px] text-xs">{path}</code>
          </li>
        ))}
      </ul>
      <div className="mt-1 flex flex-wrap justify-end gap-2 max-[780px]:flex-col max-[780px]:items-stretch">
        <Button onClick={() => navigate({ name: "repositories", repositoryId: conflict.repositoryId })}>Open Radar</Button>
        <Button
          variant="default"
          onClick={() => navigate({ name: "lane", view: "diff", repositoryId: conflict.repositoryId, laneId: first.id, path: conflict.paths[0] ?? null })}
        >
          Open diff
        </Button>
      </div>
    </article>
  );
}
