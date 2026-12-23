import { useState } from "react";
import { InlineCode } from "@/components/Code";
import { Hint } from "@/components/Hint";
import { ChevronRight } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Collapsible, CollapsibleContent, CollapsibleTrigger } from "@/components/ui/collapsible";
import { cn } from "@/lib/utils";
import { t } from "@/i18n";
import type { LaneHistory } from "../../api/types/radar";
import { Eyebrow } from "../../components/Eyebrow";
import { navigate } from "../../router/useRoute";

interface LaneCommitListProps {
  repositoryId: string;
  laneId: string;
  history: LaneHistory | null;
}

export function LaneCommitList({ repositoryId, laneId, history }: LaneCommitListProps) {
  const [open, setOpen] = useState(true);
  if (!history || (history.commits.length === 0 && history.stashes.length === 0)) {
    return null;
  }

  const count = history.commits.length + history.stashes.length;
  const entry = (kind: "commit" | "stash", sha: string, label: string) => (
    <li key={`${kind}:${sha}`}>
      <Hint label={label} side="right">
        <Button
          type="button"
          variant="ghost"
          onClick={() => navigate({ name: "revision", repositoryId, laneId, kind, sha, path: null })}
          className="h-auto min-h-0 w-full min-w-0 shrink justify-start gap-2 rounded-md p-2 text-left font-normal hover:bg-raised"
        >
          <InlineCode className="flex-none">{kind === "stash" ? t("diff.stash") : sha.slice(0, 7)}</InlineCode>
          <span className="min-w-0 truncate">{label}</span>
        </Button>
      </Hint>
    </li>
  );

  return (
    <Collapsible open={open} onOpenChange={setOpen} className="mt-5 grid grid-cols-[minmax(0,1fr)] gap-1">
      <CollapsibleTrigger asChild>
        <Button type="button" variant="ghost" size="xs" className="mb-1 h-auto min-h-0 w-fit gap-1 px-0 hover:shadow-none">
          <ChevronRight aria-hidden="true" className={cn("transition-transform duration-base", open && "rotate-90")} />
          <Eyebrow>{t("diff.commits")}</Eyebrow>
          <span className="text-[11px] text-muted-foreground tabular-nums">
            {history.hasMoreCommits ? t("diff.commitsAtLeast", { count }) : count}
          </span>
        </Button>
      </CollapsibleTrigger>
      <CollapsibleContent asChild>
        <ul className="m-0 grid list-none grid-cols-[minmax(0,1fr)] gap-0.5 p-0" aria-label={t("diff.commits")}>
          {history.commits.map((commit) => entry("commit", commit.sha, commit.subject))}
          {history.hasMoreCommits && <li className="px-2 py-1.5 text-xs text-muted-foreground">{t("diff.commitsLimited", { count: history.commits.length })}</li>}
          {history.stashes.map((stash) => entry("stash", stash.sha, stash.message))}
        </ul>
      </CollapsibleContent>
    </Collapsible>
  );
}
