import { toast } from "sonner";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { t } from "@/i18n";
import { agentSettingsShownStore, openSettings } from "../settings/settingsNavigation";
import { hooksProblem } from "./hooksProblem";

export const hooksToastId = "plugin-status";

let shown = false;
let latest: AgentCatalogEntry[] = [];

agentSettingsShownStore.subscribe(() => refreshHooksToast(latest));

function problemsOf(agents: AgentCatalogEntry[]): string[] {
  return agents.map(hooksProblem).filter((problem): problem is string => problem !== null);
}

function hide(): void {
  shown = false;
  toast.dismiss(hooksToastId);
}

function render(problems: string[]): void {
  const closed = () => {
    shown = false;
  };
  toast.warning(t("hooks.toast.title"), {
    id: hooksToastId,
    duration: Infinity,
    description: [...problems, t("hooks.toast.viewOnly")].join("\n"),
    classNames: { description: "whitespace-pre-line" },
    action: agentSettingsShownStore.get() ? undefined : { label: t("hooks.toast.openSettings"), onClick: () => openSettings("agents") },
    onDismiss: closed,
    onAutoClose: closed
  });
}

export function refreshHooksToast(agents: AgentCatalogEntry[]): void {
  latest = agents;
  if (!shown) {
    return;
  }

  const problems = problemsOf(agents);
  if (problems.length === 0) {
    hide();
  } else {
    render(problems);
  }
}

export function showHooksToast(agents: AgentCatalogEntry[]): void {
  latest = agents;
  const problems = problemsOf(agents);
  if (problems.length === 0) {
    return;
  }

  shown = true;
  render(problems);
}

export function resetHooksToast(): void {
  shown = false;
  latest = [];
}
