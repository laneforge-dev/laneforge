import { useState } from "react";
import { toast } from "sonner";
import { t } from "@/i18n";
import { GitMerge } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { StatusIcon } from "@/components/StatusIcon";
import { QuietCard } from "@/components/QuietCard";
import { InlineCode } from "@/components/Code";
import { Button } from "@/components/ui/button";
import type { LaneEntry } from "../../domain/lanes/laneModel";
import { askAgentToResolve, errorMessage } from "../../domain/laneGit/laneGitActions";
import { useResolverText } from "../../domain/laneGit/useResolverText";
import { baseConflictPrompt, type LaneBaseConflict } from "../../domain/radar/baseConflicts";
import { canStartIn } from "../../domain/lanes/newLane";

interface BaseConflictCardProps {
  lane: LaneEntry;
  conflict: LaneBaseConflict;
}

const shownPaths = 6;

export function BaseConflictCard({ lane, conflict }: BaseConflictCardProps) {
  const [asking, setAsking] = useState(false);
  const values = { base: conflict.baseBranch, count: conflict.files.length };
  const canResolve = lane.status !== "running" && (canStartIn(lane) || lane.runs.at(-1)?.kind === "Managed");

  const resolver = useResolverText(lane);

  const resolve = async () => {
    setAsking(true);
    try {
      await askAgentToResolve(lane, baseConflictPrompt(conflict));
    } catch (error) {
      toast.error(errorMessage(error, t("radar.lanes.askFailed")));
    } finally {
      setAsking(false);
    }
  };

  return (
    <QuietCard data-base-conflict="" compact>
      <div className="flex items-center justify-between gap-5">
        <Badge variant="secondary" className="gap-1.5">
          <StatusIcon tone="error" icon={GitMerge} />
          {t("pending.baseConflict.badge")}
        </Badge>
        <small className="text-muted-foreground">{lane.repositoryName}</small>
      </div>
      <h3 className="[overflow-wrap:anywhere]">{t("pending.baseConflict.title", values)}</h3>
      <p className="text-muted-foreground">{t("pending.baseConflict.summary", values)}</p>
      <ul aria-label={t("pending.baseConflict.files")} className="m-0 flex list-none flex-wrap gap-2 p-0">
        {conflict.files.slice(0, shownPaths).map((path) => (
          <li key={path}>
            <InlineCode className="inline-block">{path}</InlineCode>
          </li>
        ))}
      </ul>
      {canResolve && (
        <div className="mt-1 flex flex-wrap items-center justify-end gap-2 max-[780px]:flex-col max-[780px]:items-stretch">
          {resolver && <span className="min-w-0 flex-1 text-xs text-muted-foreground">{resolver}</span>}
          <Button variant="outline" size="sm" loading={asking} loadingLabel={t("pending.baseConflict.asking")} onClick={() => void resolve()}>
            {t("radar.lanes.action.resolve")}
          </Button>
        </div>
      )}
    </QuietCard>
  );
}
