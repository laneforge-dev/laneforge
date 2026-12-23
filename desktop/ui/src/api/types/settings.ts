import type { AgentEffort, AgentMode } from "./agents";

export interface AgentPath {
  agentId: string;
  executablePath: string | null;
}

export interface AgentModelDefault {
  agentId: string;
  model: string | null;
  effort: AgentEffort | null;
}

export interface AgentModelChoice {
  agentId: string;
  model: string | null;
  effort: AgentEffort | null;
}

export interface Settings {
  defaultMode: AgentMode;
  editor: string | null;
  discoverSessions: boolean;
  agents: AgentPath[];
  agentModels?: AgentModelDefault[] | null;
  lastUsed?: AgentModelChoice | null;
}

export interface UpdateSettingsRequest {
  defaultMode?: AgentMode | null;
  editor?: string | null;
  discoverSessions?: boolean | null;
  agents?: AgentPath[] | null;
  agentModels?: AgentModelDefault[] | null;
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
