import { RefreshCw } from "lucide-react";
import { useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { DisplayText, formatProblem, t } from "@/i18n";
import { ApiError } from "../../../api/apiError";
import type { DisplayText as DisplayTextValue } from "../../../api/types/common";
import { relativeTime } from "../../../lib/format";
import { refreshRadar } from "../../../state/actions";
import { Callout } from "@/components/Callout";
import { QuietCard } from "@/components/QuietCard";

export function useRecheck(repositoryId: string) {
  const [busy, setBusy] = useState(false);
  const run = async () => {
    setBusy(true);
    try {
      await refreshRadar(repositoryId);
    } catch (error) {
      toast.error(error instanceof ApiError ? formatProblem(error) : t("radar.check.failed"));
    } finally {
      setBusy(false);
    }
  };
  return { busy, run };
}

interface SnapshotErrorProps {
  repositoryId: string;
  error: DisplayTextValue;
  analyzedAt: string;
}

export function SnapshotError({ repositoryId, error, analyzedAt }: SnapshotErrorProps) {
  const recheck = useRecheck(repositoryId);
  return (
    <Callout
      role="alert"
      tone="error"
      title={t("radar.error.title")}
      action={
        <Button variant="outline" size="sm" loading={recheck.busy} loadingLabel={t("radar.check.busy")} onClick={() => void recheck.run()}>
          <RefreshCw aria-hidden="true" />
          {t("radar.error.retry")}
        </Button>
      }
    >
      <span className="text-xs">
        <DisplayText value={error} /> {t("radar.error.showing", { time: relativeTime(analyzedAt) })}
      </span>
    </Callout>
  );
}

export function RadarLoading() {
  return (
    <div role="status">
      <QuietCard compact>
        <span className="text-xs text-muted-foreground">{t("radar.loading")}</span>
        <Skeleton className="h-[30px] w-2/3" />
        <Skeleton className="h-[30px] w-1/2" />
        <Skeleton className="h-[30px] w-3/5" />
      </QuietCard>
    </div>
  );
}
