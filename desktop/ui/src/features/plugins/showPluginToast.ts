import { toast } from "sonner";
import type { PluginState } from "../../api/types/plugins";
import { openSettings } from "../settings/settingsNavigation";
import { pluginProblem } from "./pluginProblem";

export const pluginToastId = "plugin-status";

export function showPluginToast(plugins: PluginState[]): void {
  const problems = plugins.map(pluginProblem).filter((problem): problem is string => problem !== null);
  if (problems.length === 0) {
    return;
  }

  toast.warning("Laneforge plugin needs attention", {
    id: pluginToastId,
    duration: Infinity,
    description: [...problems, "Terminal sessions stay view only until fixed."].join("\n"),
    classNames: {
      toast: "flex-wrap! items-start!",
      content: "basis-[calc(100%-2rem)]! shrink-0!",
      description: "whitespace-pre-line",
      cancelButton: "ml-auto!",
      actionButton: "ml-0!"
    },
    action: { label: "Open settings", onClick: () => openSettings("plugins") },
    cancel: { label: "Dismiss", onClick: () => undefined }
  });
}
