import { Check, X } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import type { AgentVerification } from "../../api/types/agents";
import { relativeTime } from "../../lib/format";

interface VerificationCardProps {
  verification: AgentVerification;
}

export function VerificationCard({ verification }: VerificationCardProps) {
  return (
    <div className="mt-3 grid w-[min(82%,1000px)] grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-3 rounded-sm border border-line bg-surface p-3 max-[780px]:w-[92%]">
      {verification.passed ? <Check className="size-4 text-good" aria-hidden="true" /> : <X className="size-4 text-warn" aria-hidden="true" />}
      <div className="grid min-w-0 gap-1">
        <strong>{verification.passed ? "Verification complete" : "Verification failed"}</strong>
        <small className="truncate font-mono text-muted-foreground">
          {verification.command} · {relativeTime(verification.finishedAt)}
        </small>
      </div>
      <Badge variant={verification.passed ? "good" : "destructive"}>{verification.passed ? "Passed" : "Failed"}</Badge>
    </div>
  );
}
