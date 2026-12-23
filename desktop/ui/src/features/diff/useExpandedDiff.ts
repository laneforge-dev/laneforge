import { useEffect, useState } from "react";
import type { AppCommandId } from "../../app/appCommands";

const expandCommand: AppCommandId = "expand-diff";

export function useExpandedDiff(available: boolean) {
  const [open, setOpen] = useState(false);

  useEffect(() => {
    if (!available) {
      return;
    }

    const onMenu = (event: Event) => {
      if ((event as CustomEvent<string>).detail === expandCommand) {
        setOpen((current) => !current);
      }
    };
    window.addEventListener("laneforge:menu", onMenu);
    return () => window.removeEventListener("laneforge:menu", onMenu);
  }, [available]);

  return { open: open && available, setOpen };
}
