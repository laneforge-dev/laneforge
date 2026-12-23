import { useEffect, useState } from "react";
import { toast } from "sonner";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import type { AgentSession } from "../../api/types/agents";
import { isRunningAgent } from "../../domain/lanes/recentAgents";
import { interruptAgent } from "../../state/actions";

export function useStopAgent(session: AgentSession): { stopping: boolean; stop: () => Promise<void> } {
  const [stopping, setStopping] = useState(false);
  const working = isRunningAgent(session);

  useEffect(() => {
    if (!working) {
      setStopping(false);
    }
  }, [working]);

  const stop = async () => {
    if (!working || stopping) {
      return;
    }

    setStopping(true);
    try {
      await interruptAgent(session.id);
    } catch (error) {
      setStopping(false);
      toast.error(error instanceof ApiError ? formatProblem(error) : t("agent.prompt.stopFailed"));
    }
  };

  useEffect(() => {
    const onMenu = (event: Event) => {
      if ((event as CustomEvent<string>).detail === "stop-agent") {
        void stop();
      }
    };
    window.addEventListener("laneforge:menu", onMenu);
    return () => window.removeEventListener("laneforge:menu", onMenu);
  });

  return { stopping, stop };
}
