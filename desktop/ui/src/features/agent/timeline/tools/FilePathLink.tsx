import { navigate } from "../../../../router/useRoute";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { PathText } from "../../../../components/PathText";
import { relativeToLane, type LaneContext } from "../../../../domain/timeline/laneFiles";
import { Hint } from "../../../../components/Hint";

interface FilePathLinkProps {
  path: string;
  context: LaneContext | null;
}

export function FilePathLink({ path, context }: FilePathLinkProps) {
  const relative = relativeToLane(context, path);
  const label = relative ?? path;
  if (!relative || !context) {
    return <PathText path={label} fullPath={path} className="text-xs" />;
  }

  return (
    <Hint label={t("agent.timeline.edit.openInDiff", { path: relative })}>
    <Button
      variant="link"
      onClick={() => navigate({ name: "lane", view: "diff", repositoryId: context.repositoryId, laneId: context.lane.id, path: relative })}
      className="flex min-h-0 min-w-0 rounded-sm border-0 p-0 font-mono text-xs font-normal text-text no-underline underline-offset-2 hover:underline"
    >
      <PathText path={label} fullPath={path} />
    </Button>
    </Hint>
  );
}
