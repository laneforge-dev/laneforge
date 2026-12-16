import { useEffect, useState } from "react";
import { cn } from "@/lib/utils";
import { Topbar } from "@/components/shell/Topbar";
import { AgentCatalogSettings } from "./AgentCatalogSettings";
import { AppearanceSettings } from "./AppearanceSettings";
import { BudgetSettings } from "./BudgetSettings";
import { ExecutableSettings } from "./ExecutableSettings";
import { ModeSettings } from "./ModeSettings";
import { RepositorySettings } from "./RepositorySettings";
import { useStore } from "../../state/createStore";
import { requestedSettingsTabStore, type SettingsTab } from "./settingsNavigation";

export { openSettings, type SettingsTab } from "./settingsNavigation";

const tabs: { id: SettingsTab; label: string }[] = [
  { id: "workspace", label: "Workspace" },
  { id: "agent-defaults", label: "Agent defaults" },
  { id: "tools", label: "Tools" },
  { id: "agents", label: "Agents" },
  { id: "budgets", label: "Budgets" },
  { id: "appearance", label: "Appearance" }
];

function panel(tab: SettingsTab) {
  switch (tab) {
    case "workspace":
      return (
        <>
          <RepositorySettings />
          <div className="mt-[18px] rounded-[var(--r-md)] border border-line bg-raised p-4">
            <strong>Repository state is local</strong>
            <p className="text-muted-foreground">No source code leaves your machine unless an agent tool explicitly sends it.</p>
          </div>
        </>
      );
    case "agent-defaults":
      return <ModeSettings />;
    case "tools":
      return <ExecutableSettings />;
    case "agents":
      return <AgentCatalogSettings />;
    case "budgets":
      return <BudgetSettings />;
    case "appearance":
      return <AppearanceSettings />;
  }
}

export function SettingsView() {
  const requestedTab = useStore(requestedSettingsTabStore);
  const [tab, setTab] = useState<SettingsTab>(() => requestedTab ?? "workspace");

  useEffect(() => {
    if (requestedTab) {
      setTab(requestedTab);
      requestedSettingsTabStore.set(null);
    }
  }, [requestedTab]);

  return (
    <section className="flex h-full min-w-0 flex-col">
      <Topbar title="Settings" subtitle="Workspace, agents, tools, and limits" />
      <div className="grid min-h-0 flex-1 grid-cols-[170px_minmax(0,1fr)] max-[780px]:grid-cols-1 max-[780px]:grid-rows-[auto_minmax(0,1fr)]">
        <nav
          aria-label="Settings sections"
          className="grid content-start gap-[3px] border-r border-line p-4 max-[780px]:flex max-[780px]:gap-1 max-[780px]:overflow-x-auto max-[780px]:border-r-0 max-[780px]:border-b max-[780px]:px-4 max-[780px]:py-3"
        >
          {tabs.map((item) => (
            <button
              key={item.id}
              type="button"
              aria-current={tab === item.id ? "page" : undefined}
              onClick={() => setTab(item.id)}
              className={cn(
                "min-h-9 w-full cursor-pointer rounded-[6px] p-2 text-left whitespace-nowrap text-muted-foreground hover:bg-surface hover:text-text max-[780px]:w-auto max-[780px]:flex-none",
                tab === item.id && "bg-surface text-text"
              )}
            >
              {item.label}
            </button>
          ))}
        </nav>
        <div className="min-h-0 overflow-y-auto">
          <div className="w-full max-w-[1180px] p-[clamp(20px,3vw,32px)] max-[720px]:px-3.5 max-[720px]:py-[18px]">{panel(tab)}</div>
        </div>
      </div>
    </section>
  );
}
