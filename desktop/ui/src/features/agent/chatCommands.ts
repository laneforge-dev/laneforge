import type { MessageKey } from "@/i18n";
import type { AgentMode } from "../../api/types/agents";
import { agentModeLabel, agentModes } from "../../domain/lanes/modeLabels";

export type ChatCommandName = "stop" | "end" | "clear" | "mode" | "diff" | "cost" | "usage" | "help";

export interface ChatCommand {
  name: ChatCommandName;
  description: MessageKey;
  argument?: string;
}

interface ParsedCommand {
  command: ChatCommand;
  argument: string;
}

export const chatCommands: ChatCommand[] = [
  { name: "stop", description: "agent.chat.command.stop" },
  { name: "mode", argument: "mode", description: "agent.chat.command.mode" },
  { name: "clear", description: "agent.chat.command.clear" },
  { name: "diff", description: "agent.chat.command.diff" },
  { name: "cost", description: "agent.chat.command.cost" },
  { name: "usage", description: "agent.chat.command.usage" },
  { name: "help", description: "agent.chat.command.help" },
  { name: "end", description: "agent.chat.command.end" }
];

export function commandQuery(text: string): string | null {
  const match = /^\/(\S*)$/.exec(text);
  return match ? match[1].toLowerCase() : null;
}

export function matchCommands(query: string, working: boolean): ChatCommand[] {
  return chatCommands.filter((command) => command.name.startsWith(query) && (working || command.name !== "stop"));
}

export function modeQuery(text: string): string | null {
  const match = /^\/mode\s+(\S*)$/i.exec(text);
  return match ? match[1].toLowerCase() : null;
}

export function matchModes(query: string): AgentMode[] {
  return agentModes.filter((mode) => mode.toLowerCase().startsWith(query) || agentModeLabel(mode).toLowerCase().startsWith(query));
}

export function findMode(argument: string): AgentMode | null {
  return agentModes.find((mode) => mode.toLowerCase() === argument.toLowerCase()) ?? null;
}

const agentCommandEscape = "//";

export function agentCommandText(text: string): string {
  return text.startsWith(agentCommandEscape) ? text.slice(1) : text;
}

export function exactCommand(text: string): ParsedCommand | null {
  const match = /^\/(\S+)(?:\s+(\S+))?$/.exec(text.trim());
  const command = match ? chatCommands.find((candidate) => candidate.name === match[1].toLowerCase()) : undefined;
  if (!match || !command || (match[2] !== undefined && !command.argument)) {
    return null;
  }

  return { command, argument: match[2] ?? "" };
}
