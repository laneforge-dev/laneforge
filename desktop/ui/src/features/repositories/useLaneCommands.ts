import { useEffect } from "react";
import type { AppCommandId } from "../../app/appCommands";

type LaneCommandHandlers = Partial<Record<AppCommandId, () => void>>;

export function useLaneCommands(handlers: LaneCommandHandlers): void {
  useEffect(() => {
    const onMenu = (event: Event) => {
      const command = (event as CustomEvent<string>).detail as AppCommandId;
      handlers[command]?.();
    };
    window.addEventListener("laneforge:menu", onMenu);
    return () => window.removeEventListener("laneforge:menu", onMenu);
  });
}
