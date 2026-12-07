import { Command } from "cmdk";
import { appCommands, commandShortcutLabel, type AppCommandId } from "../app/appCommands";
import { runMenuCommand } from "../app/menuCommands";
import { useStore } from "../state/createStore";
import { agentsStore, repositoriesStore, uiStore } from "../state/stores";
import { navigate } from "../router/useRoute";
import { folderName, vendorLabel } from "../lib/format";

const quickActions: AppCommandId[] = ["new-agent", "radar", "needs-you", "costs", "agents", "cockpit", "optimization", "limits", "settings"];

const actionLabels: Partial<Record<AppCommandId, string>> = {
  radar: "Open Radar",
  "needs-you": "Review attention inbox",
  costs: "Open costs",
  agents: "Show agents",
  cockpit: "Open cockpit",
  optimization: "Open optimization",
  limits: "Open usage limits",
  settings: "Open settings"
};

const itemClass =
  "flex min-h-9 w-full cursor-pointer items-center gap-2 rounded-sm px-3 text-left data-[selected=true]:bg-raised";
const groupClass =
  "[&_[cmdk-group-heading]]:px-3 [&_[cmdk-group-heading]]:pt-2 [&_[cmdk-group-heading]]:pb-1 [&_[cmdk-group-heading]]:text-[11px] [&_[cmdk-group-heading]]:font-bold [&_[cmdk-group-heading]]:tracking-[.12em] [&_[cmdk-group-heading]]:text-brand-ink [&_[cmdk-group-heading]]:uppercase";

export function CommandMenu() {
  const ui = useStore(uiStore);
  const agents = Object.values(useStore(agentsStore)).sort((left, right) => right.updatedAt.localeCompare(left.updatedAt));
  const repositories = useStore(repositoriesStore);
  const close = () => uiStore.set((current) => ({ ...current, commandMenuOpen: false }));
  const run = (action: () => void) => {
    close();
    action();
  };

  return (
    <Command.Dialog
      open={ui.commandMenuOpen}
      onOpenChange={(open) => uiStore.set((current) => ({ ...current, commandMenuOpen: open }))}
      label="Command menu"
      overlayClassName="fixed inset-0 z-40 bg-black/60 backdrop-blur-[3px]"
      contentClassName="fixed top-[75px] left-1/2 z-50 w-[min(480px,calc(100vw-32px))] -translate-x-1/2 rounded-[var(--r-md)] border border-line-strong bg-surface p-2 text-text shadow-overlay"
    >
      <div className="flex border-b border-line px-3 py-2 focus-within:outline-2 focus-within:-outline-offset-2 focus-within:outline-ring">
        <Command.Input
          className="min-h-7 flex-1 border-0 bg-transparent text-text outline-none placeholder:text-faint"
          placeholder="Search commands and pages…"
        />
      </div>
      <Command.List className="max-h-[360px] overflow-y-auto pt-1">
        <Command.Empty className="px-3 py-3 text-muted-foreground">Nothing matches.</Command.Empty>
        <Command.Group heading="Quick actions" className={groupClass}>
          {quickActions.map((id) => (
            <Command.Item key={id} value={`action ${actionLabels[id] ?? appCommands[id].label}`} onSelect={() => run(() => runMenuCommand(id))} className={itemClass}>
              {actionLabels[id] ?? appCommands[id].label}
              <small className="ml-auto font-mono tracking-[.04em] text-muted-foreground">{commandShortcutLabel(id)}</small>
            </Command.Item>
          ))}
        </Command.Group>
        {repositories.length > 0 && (
          <Command.Group heading="Radar" className={groupClass}>
            {repositories.map((repository) => (
              <Command.Item
                key={repository.id}
                value={`radar ${repository.name}`}
                onSelect={() => run(() => navigate({ name: "radar", repositoryId: repository.id }))}
                className={itemClass}
              >
                {repository.name}
              </Command.Item>
            ))}
          </Command.Group>
        )}
        {agents.length > 0 && (
          <Command.Group heading="Sessions" className={groupClass}>
            {agents.slice(0, 50).map((agent) => (
              <Command.Item
                key={agent.id}
                value={`agent ${agent.title ?? ""} ${folderName(agent.cwd)} ${agent.id}`}
                onSelect={() => run(() => navigate({ name: "agent", id: agent.id }))}
                className={itemClass}
              >
                <span className="min-w-0 truncate">{agent.title ?? folderName(agent.cwd)}</span>
                <small className="ml-auto whitespace-nowrap text-muted-foreground">
                  {vendorLabel(agent.vendor)} · {agent.status}
                </small>
              </Command.Item>
            ))}
          </Command.Group>
        )}
      </Command.List>
    </Command.Dialog>
  );
}
