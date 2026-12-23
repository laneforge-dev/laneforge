import type { ReactNode } from "react";
import { Bot, FolderGit2, Palette, Settings2, SlidersHorizontal, Wrench, type LucideIcon } from "lucide-react";
import { t, type MessageKey } from "@/i18n";
import { AgentCheckStatus, AgentSettings } from "./AgentSettings";
import { AppearanceSettings, ThemeSettings } from "./AppearanceSettings";
import { EditorSettingsRow } from "./EditorSettingsRow";
import { ModeSettings, SessionSettings } from "./ModeSettings";
import { RepositoryActions, RepositorySettings } from "./RepositorySettings";
import type { SettingsPageId } from "./settingsPageIds";
import { RowCard } from "./ToolCard";
import { ToolSettings } from "./ToolSettings";

export type SettingsGroupId = "workspace" | "agents" | "preferences";

interface SettingsSectionDefinition {
  id: string;
  title?: MessageKey;
  description?: MessageKey;
  keywords: MessageKey;
  body: () => ReactNode;
}

export interface SettingsPageDefinition {
  id: SettingsPageId;
  group: SettingsGroupId;
  title: MessageKey;
  description?: MessageKey;
  icon: LucideIcon;
  aside?: () => ReactNode;
  sections: SettingsSectionDefinition[];
}

export const groupTitles: Record<SettingsGroupId, MessageKey> = {
  workspace: "settings.group.workspace",
  agents: "settings.group.agents",
  preferences: "settings.group.preferences"
};

function PrivacyNote() {
  return (
    <p className="text-[12px] text-muted-foreground">
      {t("settings.workspace.localTitle")}. {t("settings.workspace.localInfo")}
    </p>
  );
}

function EditorCard() {
  return (
    <RowCard>
      <EditorSettingsRow />
    </RowCard>
  );
}

export const settingsPages: SettingsPageDefinition[] = [
  {
    id: "general",
    group: "workspace",
    title: "settings.page.general.title",
    description: "settings.page.general.description",
    icon: SlidersHorizontal,
    sections: [
      { id: "sessions", title: "settings.section.sessions.title", keywords: "settings.section.sessions.keywords", body: () => <SessionSettings /> },
      { id: "privacy", title: "settings.section.privacy.title", keywords: "settings.section.privacy.keywords", body: () => <PrivacyNote /> }
    ]
  },
  {
    id: "repositories",
    group: "workspace",
    title: "settings.page.repositories.title",
    description: "settings.page.repositories.description",
    icon: FolderGit2,
    aside: () => <RepositoryActions />,
    sections: [{ id: "repositories", keywords: "settings.section.repositories.keywords", body: () => <RepositorySettings /> }]
  },
  {
    id: "agent-defaults",
    group: "agents",
    title: "settings.page.agentDefaults.title",
    description: "settings.page.agentDefaults.description",
    icon: Settings2,
    sections: [{ id: "defaults", keywords: "settings.section.defaults.keywords", body: () => <ModeSettings /> }]
  },
  {
    id: "agents",
    group: "agents",
    title: "settings.page.agents.title",
    description: "settings.page.agents.description",
    icon: Bot,
    aside: () => <AgentCheckStatus />,
    sections: [{ id: "agents", keywords: "settings.section.agents.keywords", body: () => <AgentSettings /> }]
  },
  {
    id: "tools",
    group: "agents",
    title: "settings.page.tools.title",
    description: "settings.page.tools.description",
    icon: Wrench,
    sections: [
      { id: "git", keywords: "settings.section.git.keywords", body: () => <ToolSettings /> },
      { id: "editor", keywords: "settings.section.editor.keywords", body: () => <EditorCard /> }
    ]
  },
  {
    id: "appearance",
    group: "preferences",
    title: "settings.page.appearance.title",
    description: "settings.page.appearance.description",
    icon: Palette,
    sections: [
      { id: "theme", title: "settings.section.theme.title", keywords: "settings.section.theme.keywords", body: () => <ThemeSettings /> },
      { id: "accent", title: "settings.section.accent.title", keywords: "settings.section.accent.keywords", body: () => <AppearanceSettings /> }
    ]
  }
];

export function sectionMatches(page: SettingsPageDefinition, section: SettingsSectionDefinition, query: string): boolean {
  const haystack = [t(groupTitles[page.group]), t(page.title), section.title && t(section.title), section.description && t(section.description), t(section.keywords)]
    .filter(Boolean)
    .join(" ")
    .toLowerCase();
  return query
    .toLowerCase()
    .split(/\s+/)
    .filter(Boolean)
    .every((word) => haystack.includes(word));
}
