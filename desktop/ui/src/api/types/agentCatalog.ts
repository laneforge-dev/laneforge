import type { AgentEffort } from "./agents";
import type { DisplayText } from "./common";

export type AgentLiveMode = "Shared" | "Exclusive";

export type AgentReadinessState = "Ready" | "Warning" | "NotReady" | "CheckFailed";

export type AgentReadinessStep = "Executable" | "Version" | "SignIn" | "Hooks";

export type AgentReadinessWarningKind =
  | "SignInExpiresSoon"
  | "ApiKeyBilling"
  | "DaemonNotRunning"
  | "DaemonOutdated"
  | "DaemonSignedOut"
  | "HooksNotExecutable";

export type AgentHookInstallStatus = "Installed" | "NotInstalled" | "Outdated" | "Untrusted" | "CliMissing" | "CheckFailed";

export interface AgentReadinessWarning {
  kind: AgentReadinessWarningKind;
  message: DisplayText;
}

export interface AgentReadiness {
  state: AgentReadinessState;
  failedStep: AgentReadinessStep | null;
  message: DisplayText;
  executablePath: string | null;
  version: string | null;
  warnings: AgentReadinessWarning[];
  checkedAt: string;
}

export interface AgentHookInstall {
  status: AgentHookInstallStatus;
  message: DisplayText | null;
}

export interface AgentCatalogEntry {
  agentId: string;
  displayName: string;
  liveMode: AgentLiveMode;
  canForkActiveSession: boolean;
  hasUsageLimits: boolean;
  readiness: AgentReadiness;
  hooks: AgentHookInstall;
}

export type GitReadiness = "Ready" | "NotFound" | "TooOld";

export interface GitTool {
  readiness: GitReadiness;
  executablePath: string | null;
  version: string | null;
  minimumVersion: string;
  message: DisplayText;
}

export interface GitHubTool {
  found: boolean;
  version: string | null;
  signedIn: boolean;
  account: string | null;
}

export interface AgentTools {
  git: GitTool;
  gitHub: GitHubTool;
}

export interface AgentCatalog {
  agents: AgentCatalogEntry[];
  tools: AgentTools;
}

export interface AgentAvailabilityChanged {
  agent: AgentCatalogEntry;
}

export interface AgentModel {
  id: string;
  displayName: string;
  supportsEffort: boolean;
  effortLevels: AgentEffort[];
}

export interface AgentModels {
  agentId: string;
  defaultEffortLevels: AgentEffort[];
  models: AgentModel[];
}

export interface AgentModelsResponse {
  agents: AgentModels[];
  failedAgents?: string[];
}
