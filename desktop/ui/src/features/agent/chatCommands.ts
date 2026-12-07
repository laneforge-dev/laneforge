import type { AgentMode } from "../../api/types/agents";
import { agentModes } from "../agents/modeLabels";

export type ChatCommandName = "stop" | "end" | "clear" | "mode" | "diff" | "radar" | "cost" | "usage" | "help";

export interface ChatCommand {
  name: ChatCommandName;
  description: string;
  argument?: string;
}

export interface ParsedCommand {
  command: ChatCommand;
  argument: string;
}

export const chatCommands: ChatCommand[] = [
  { name: "stop", description: "Stop the current turn" },
  { name: "end", description: "End the session. Send a message to resume it later" },
  { name: "clear", description: "Start a fresh conversation in the same lane" },
  { name: "mode", argument: "mode", description: "Switch the permission mode from the next turn" },
  { name: "diff", description: "Open this lane's diff" },
  { name: "radar", description: "Open the radar for this repository" },
  { name: "cost", description: "Show tokens and cost of this session" },
  { name: "usage", description: "Show the account usage limits of this agent" },
  { name: "help", description: "Show all commands and keys" }
];

export function commandQuery(text: string): string | null {
  const match = /^\/(\S*)$/.exec(text);
  return match ? match[1].toLowerCase() : null;
}

export function matchCommands(query: string): ChatCommand[] {
  return chatCommands.filter((command) => command.name.startsWith(query));
}

export function modeQuery(text: string): string | null {
  const match = /^\/mode\s+(\S*)$/i.exec(text);
  return match ? match[1].toLowerCase() : null;
}

export function matchModes(query: string): AgentMode[] {
  return agentModes.filter((mode) => mode.toLowerCase().startsWith(query));
}

export function findMode(argument: string): AgentMode | null {
  return agentModes.find((mode) => mode.toLowerCase() === argument.toLowerCase()) ?? null;
}

export function exactCommand(text: string): ParsedCommand | null {
  const match = /^\/(\S+)(?:\s+(\S+))?$/.exec(text.trim());
  const command = match ? chatCommands.find((candidate) => candidate.name === match[1].toLowerCase()) : undefined;
  if (!match || !command || (match[2] !== undefined && !command.argument)) {
    return null;
  }

  return { command, argument: match[2] ?? "" };
}
