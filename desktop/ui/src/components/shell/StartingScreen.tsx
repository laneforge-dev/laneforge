import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { isTauri } from "../../api/hostConnection";
import type { HostRecovery } from "../../state/stores";
import { ShellSkeleton, StatusCard } from "./ConnectionParts";

const startingGraceMs = 1000;
const startingSlowMs = 5000;

export function StartingScreen() {
  const [elapsed, setElapsed] = useState(0);

  useEffect(() => {
    const started = Date.now();
    const timer = window.setInterval(() => setElapsed(Date.now() - started), 250);
    return () => window.clearInterval(timer);
  }, []);

  return (
    <ShellSkeleton busy={elapsed >= startingGraceMs}>
      <span role="status" aria-live="polite" className="sr-only">
        {t("host.startingTitle")}
      </span>
      {elapsed >= startingSlowMs && (
        <div className="absolute inset-x-0 bottom-8 grid place-items-center">
          <span className="text-[12px] text-muted-foreground">{t("host.startingSlow")}</span>
        </div>
      )}
    </ShellSkeleton>
  );
}

interface StartFailedScreenProps {
  message: string;
  recovery: HostRecovery;
  onRetry: () => void;
  onQuit: () => void;
}

export function StartFailedScreen({ message, recovery, onRetry, onQuit }: StartFailedScreenProps) {
  return (
    <ShellSkeleton dimmed>
      <StatusCard role="alert">
        <div className="grid gap-1">
          <h2 className="text-[13.5px] font-semibold">{recovery === "restart" ? t("host.stoppedTitle") : t("host.failedTitle")}</h2>
          <p className="text-[12.5px] text-muted-foreground">{message}</p>
        </div>
        <div className="flex justify-end gap-2">
          {isTauri() && (
            <Button size="sm" variant="ghost" onClick={onQuit}>
              {t("host.quit")}
            </Button>
          )}
          <Button size="sm" variant="default" onClick={onRetry} autoFocus>
            {recovery === "restart" ? t("host.restart") : t("host.retry")}
          </Button>
        </div>
      </StatusCard>
    </ShellSkeleton>
  );
}
