import { navigate } from "../../../../router/useRoute";
import { relativeToLane, type LaneContext } from "../laneFiles";

interface FilePathLinkProps {
  path: string;
  context: LaneContext | null;
}

export function FilePathLink({ path, context }: FilePathLinkProps) {
  const relative = relativeToLane(context, path);
  const label = relative ?? path;
  if (!relative || !context) {
    return <span className="min-w-0 truncate font-mono text-xs">{label}</span>;
  }

  return (
    <button
      type="button"
      title={`Open ${relative} in the lane diff`}
      onClick={() => navigate({ name: "lane", view: "diff", repositoryId: context.repositoryId, laneId: context.lane.id, path: relative })}
      className="min-w-0 cursor-pointer truncate rounded-[4px] font-mono text-xs text-brand-ink underline-offset-2 hover:underline"
    >
      {label}
    </button>
  );
}
