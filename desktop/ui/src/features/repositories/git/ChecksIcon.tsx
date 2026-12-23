import { CircleCheck, CircleDashed, CircleX, type LucideIcon } from "lucide-react";
import { t, type MessageKey } from "@/i18n";
import { cn } from "@/lib/utils";
import type { LanePullRequest } from "../../../api/types/laneGit";
import { Hint } from "../../../components/Hint";

const checksIcons: Record<Exclude<LanePullRequest["checks"], "None">, { icon: LucideIcon; label: MessageKey; className: string }> = {
  Pending: { icon: CircleDashed, label: "repositories.lane.git.checks.pending", className: "text-muted-foreground" },
  Passing: { icon: CircleCheck, label: "repositories.lane.git.checks.passing", className: "text-good" },
  Failing: { icon: CircleX, label: "repositories.lane.git.checks.failing", className: "text-destructive" }
};

export function ChecksIcon({ checks }: { checks: LanePullRequest["checks"] }) {
  if (checks === "None") {
    return null;
  }

  const { icon: Icon, label, className } = checksIcons[checks];
  return (
    <Hint label={t(label)}>
      <span role="img" tabIndex={0} aria-label={t(label)} data-checks={checks} className={cn("inline-flex rounded-sm focus-ring", className)}>
        <Icon aria-hidden="true" className="size-3.5" />
      </span>
    </Hint>
  );
}
