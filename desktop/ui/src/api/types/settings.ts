import type { AgentMode } from "./agents";

export interface AgentPath {
  agentId: string;
  executablePath: string | null;
}

export interface Settings {
  defaultMode: AgentMode;
  preferredAgent: string;
  missingPreferredAgent: string | null;
  conciseResponses: boolean;
  compactCommandOutput: boolean;
  editor: string | null;
  discoverSessions: boolean;
  agents: AgentPath[];
}

export interface UpdateSettingsRequest {
  defaultMode: AgentMode;
  preferredAgent?: string | null;
  conciseResponses?: boolean | null;
  compactCommandOutput?: boolean | null;
  editor?: string | null;
  discoverSessions?: boolean | null;
  agents?: AgentPath[] | null;
}

export interface SettingsChanged {
  group: string;
}

export interface Editor {
  id: string;
  name: string;
}

export interface EditorsResponse {
  editors: Editor[];
}
