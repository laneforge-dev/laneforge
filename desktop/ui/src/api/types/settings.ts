import type { AgentMode, AgentVendor } from "./agents";

export interface Settings {
  defaultMode: AgentMode;
  claudePath: string | null;
  codexPath: string | null;
  preferredVendor?: AgentVendor;
  conciseResponses?: boolean;
  compactCommandOutput?: boolean;
  editor?: string | null;
  discoverSessions?: boolean;
}

export interface UpdateSettingsRequest {
  defaultMode: AgentMode;
  claudePath: string | null;
  codexPath: string | null;
  preferredVendor?: AgentVendor | null;
  conciseResponses?: boolean | null;
  compactCommandOutput?: boolean | null;
  editor?: string | null;
  discoverSessions?: boolean | null;
}

export type CodexLoginStatus = "Unknown" | "LoggedIn" | "NotLoggedIn";

export interface AgentTools {
  claudePath: string | null;
  codexPath: string | null;
  codexLogin: CodexLoginStatus;
  claudeVersion?: string | null;
  codexVersion?: string | null;
  gitHubCliPath?: string | null;
  gitHubCliVersion?: string | null;
  gitHubAuthenticated?: boolean | null;
}

export interface Editor {
  id: string;
  name: string;
}

export interface EditorsResponse {
  editors: Editor[];
}
