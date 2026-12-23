import type { AgentCatalogEntry, AgentTools, AgentReadinessWarningKind } from "../../api/types/agentCatalog";
import { displayTextToString, t, type MessageKey } from "@/i18n";
import { canInstallHooks } from "../../domain/agentCatalog/hooksProblem";

type AgentProblemFix = "check" | "hooks" | null;

type AgentProblemSeverity = "warning" | "error";

export interface AgentProblem {
  id: string;
  title: string;
  detail: string | null;
  fix: AgentProblemFix;
  severity: AgentProblemSeverity;
}

const warningTitles: Record<AgentReadinessWarningKind, MessageKey> = {
  SignInExpiresSoon: "settings.agents.warning.SignInExpiresSoon",
  ApiKeyBilling: "settings.agents.warning.ApiKeyBilling",
  DaemonNotRunning: "settings.agents.warning.DaemonNotRunning",
  DaemonOutdated: "settings.agents.warning.DaemonOutdated",
  DaemonSignedOut: "settings.agents.warning.DaemonSignedOut",
  HooksNotExecutable: "settings.agents.warning.HooksNotExecutable"
};

function readinessProblems(agent: AgentCatalogEntry): AgentProblem[] {
  const { readiness } = agent;
  const message = displayTextToString(readiness.message) || null;
  switch (readiness.state) {
    case "NotReady":
      return [{ id: "readiness", title: t("settings.agents.readiness.NotReady"), detail: message, fix: "check", severity: "error" }];
    case "CheckFailed":
      return [{ id: "readiness", title: t("settings.agents.readiness.CheckFailed"), detail: message, fix: "check", severity: "error" }];
    case "Warning": {
      const warnings = readiness.warnings.map((warning) => ({
        id: `warning-${warning.kind}`,
        title: t(warningTitles[warning.kind]),
        detail: displayTextToString(warning.message) || null,
        fix: null,
        severity: "warning" as const
      }));
      return warnings.length > 0 ? warnings : [{ id: "readiness", title: t("settings.agents.readiness.Warning"), detail: message, fix: null, severity: "warning" }];
    }
    default:
      return [];
  }
}

function hookProblems(agent: AgentCatalogEntry): AgentProblem[] {
  if (!canInstallHooks(agent)) {
    return [];
  }

  const status = agent.hooks.status as "NotInstalled" | "Outdated" | "Untrusted";
  const detail = agent.hooks.message ? displayTextToString(agent.hooks.message) : t(`settings.agents.hookDetail.${status}`);
  return [{ id: "hooks", title: t(`settings.agents.hook.${status}`), detail, fix: "hooks", severity: "warning" }];
}

export function agentProblems(agent: AgentCatalogEntry): AgentProblem[] {
  const hooks = hookProblems(agent);
  const readiness = hooks.length > 0 && agent.readiness.failedStep === "Hooks" ? [] : readinessProblems(agent);
  return [...readiness, ...hooks];
}

export function gitProblem(tools: AgentTools): string | null {
  switch (tools.git.readiness) {
    case "NotFound":
      return t("settings.tools.gitNotFound");
    case "TooOld":
      return t("settings.tools.gitTooOld", { minimumVersion: tools.git.minimumVersion });
    default:
      return null;
  }
}

export function gitHubProblem(tools: AgentTools): string | null {
  if (!tools.gitHub.found) {
    return t("settings.tools.gitHubNotFound");
  }

  return tools.gitHub.signedIn ? null : t("settings.tools.gitHubSignedOut");
}
