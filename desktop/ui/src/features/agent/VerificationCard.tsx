import { Badge } from "@/components/ui/badge";
import type { AgentVerification } from "../../api/types/agents";
import { relativeTime } from "../../lib/format";
import { QuietCard } from "../../components/QuietCard";
import { StatusIcon } from "../../components/StatusIcon";
import { t } from "@/i18n";

interface VerificationCardProps {
  verification: AgentVerification;
}

export function VerificationCard({ verification }: VerificationCardProps) {
  return (
    <QuietCard compact className="mt-3 w-full grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-3">
      <StatusIcon tone={verification.passed ? "success" : "error"} className="size-4" />
      <div className="grid min-w-0 gap-1">
        <strong className="font-medium">{verification.passed ? t("agent.verification.passed") : t("agent.verification.failed")}</strong>
        <small className="truncate font-mono text-muted-foreground">
          {verification.command} · {relativeTime(verification.finishedAt)}
        </small>
      </div>
      <Badge variant="secondary">{verification.passed ? t("agent.verification.passedBadge") : t("agent.verification.failedBadge")}</Badge>
    </QuietCard>
  );
}
