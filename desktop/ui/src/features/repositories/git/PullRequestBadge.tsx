import { GitMerge } from "lucide-react";
import { toast } from "sonner";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { t, type MessageKey } from "@/i18n";
import type { LanePullRequest } from "../../../api/types/laneGit";
import { Hint } from "../../../components/Hint";
import { StatusIcon, type StatusTone } from "../../../components/StatusIcon";
import { openExternal } from "../../../lib/openExternal";

const reviewLabels: Record<LanePullRequest["review"], MessageKey | null> = {
  None: null,
  ReviewRequired: "repositories.lane.git.review.required",
  Approved: "repositories.lane.git.review.approved",
  ChangesRequested: "repositories.lane.git.review.changesRequested"
};

const stateLabels: Record<LanePullRequest["state"], MessageKey> = {
  Open: "repositories.lane.git.state.open",
  Closed: "repositories.lane.git.state.closed",
  Merged: "repositories.lane.git.state.merged"
};

function pullRequestTone(pullRequest: LanePullRequest): StatusTone | null {
  if (pullRequest.state === "Merged") {
    return "success";
  }

  if (pullRequest.state === "Closed" || pullRequest.checks === "Failing" || pullRequest.review === "ChangesRequested") {
    return "error";
  }

  return null;
}

const badgeWidths = {
  normal: {
    full: "hidden @min-[1200px]/topbar:inline",
    medium: "hidden @min-[760px]/topbar:inline @min-[1200px]/topbar:hidden",
    compact: "@min-[760px]/topbar:hidden"
  },
  crowded: {
    full: "hidden @min-[1500px]/topbar:inline",
    medium: "hidden @min-[1200px]/topbar:inline @min-[1500px]/topbar:hidden",
    compact: "@min-[1200px]/topbar:hidden"
  }
};

export function PullRequestBadge({ pullRequest, crowded }: { pullRequest: LanePullRequest; crowded: boolean }) {
  const review = reviewLabels[pullRequest.review];
  const state = pullRequest.isDraft ? t("repositories.lane.git.state.draft") : t(stateLabels[pullRequest.state]);
  const badge = (parts: string) => t("repositories.lane.git.pullRequestBadge", { number: String(pullRequest.number), parts });
  const full = badge([state, review ? t(review) : null].filter(Boolean).join(" · "));
  const tone = pullRequestTone(pullRequest);
  const widths = crowded ? badgeWidths.crowded : badgeWidths.normal;
  return (
    <Hint
      label={
        <span className="block">
          <span className="block">{full}</span>
          {t("repositories.lane.git.openPullRequest", { title: pullRequest.title })}
        </span>
      }
    >
      <Button
        variant="ghost"
        size="xs"
        className="min-h-0 border-0 p-0 hover:shadow-none"
        aria-label={full}
        data-pull-request={pullRequest.state}
        onClick={() => void openExternal(pullRequest.url).catch(() => toast.error(t("repositories.lane.git.gitHubFailed")))}
      >
        <Badge variant="secondary" data-pull-request-tone={tone ?? undefined}>
          {tone && <StatusIcon tone={tone} icon={tone === "success" ? GitMerge : undefined} className="size-3" />}
          <span className={widths.full}>{full}</span>
          <span className={widths.medium}>{badge(state)}</span>
          <span className={widths.compact}>{state}</span>
        </Badge>
      </Button>
    </Hint>
  );
}
