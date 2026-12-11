import { toast } from "sonner";
import type { PluginState } from "../../api/types/plugins";
import { openSettings } from "../settings/settingsNavigation";
import { pluginProblem } from "./pluginProblem";

export const pluginToastId = "plugin-status";

export function dismissPluginToastIfHealthy(plugins: PluginState[]): void {
  if (plugins.every((plugin) => pluginProblem(plugin) === null)) {
    toast.dismiss(pluginToastId);
  }
}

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
      toast: "flex-wrap! items-start! gap-x-2! gap-y-3! px-4! py-3.5!",
      icon: "m-0! mr-1! h-5! items-center!",
      content: "basis-[calc(100%-2rem)]! shrink-0! gap-0!",
      title: "leading-5!",
      description: "whitespace-pre-line leading-5!",
      cancelButton: "ml-auto! h-7! px-3!",
      actionButton: "ml-0! h-7! px-3!"
    },
    action: { label: "Open settings", onClick: () => openSettings("plugins") },
    cancel: { label: "Dismiss", onClick: () => undefined }
  });
}
