import { useState } from "react";
import { toast } from "sonner";
import { FolderOpen, RefreshCw } from "lucide-react";
import type { AgentCatalogEntry, AgentHookInstallStatus } from "../../api/types/agentCatalog";
import { Button } from "@/components/ui/button";
import { InstallHooksButton } from "@/components/agents/InstallHooksButton";
import { displayTextToString, t, type MessageKey } from "@/i18n";
import { cn } from "@/lib/utils";
import { checkAgent, loadAgentCatalog, useAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import { useStore } from "../../state/createStore";
import { settingsStore } from "../../state/stores";
import { relativeTime } from "../../lib/format";
import { agentProblems, type AgentProblem } from "./agentProblems";
import { problemMessage } from "./errorMessages";
import { ExecutableDialog } from "./ExecutableDialog";
import { RemoveHooksAction } from "./RemoveHooksAction";
import { IconAction } from "@/components/IconAction";
import { DetailRow, ProblemRow, ToolCard, type ToolStatus } from "./ToolCard";
import { CatalogPlaceholder } from "./CatalogPlaceholder";
import { Hint } from "@/components/Hint";
import { AgentModelPicker } from "@/components/agents/AgentModelPicker";
import { defaultChoice } from "../../domain/agentModels/agentModels";
import { persistAgentModel } from "./persistSettings";

const hookLabels: Record<AgentHookInstallStatus, MessageKey> = {
  Installed: "settings.agents.hook.Installed",
  NotInstalled: "settings.agents.hook.NotInstalled",
  Outdated: "settings.agents.hook.Outdated",
  Untrusted: "settings.agents.hook.Untrusted",
  CliMissing: "settings.agents.hook.CliMissing",
  CheckFailed: "settings.agents.hook.CheckFailed"
};

async function checkAgain(agent: AgentCatalogEntry) {
  try {
    await checkAgent(agent.agentId);
  } catch (error) {
    toast.error(problemMessage(error, t("settings.agents.checkFailed", { agent: agent.displayName })));
  }
}

function ProblemFix({ agent, problem, checking }: { agent: AgentCatalogEntry; problem: AgentProblem; checking: boolean }) {
  switch (problem.fix) {
    case "hooks":
      return <InstallHooksButton agent={agent} />;
    case "check":
      return (
        <Button size="sm" loading={checking} loadingLabel={t("settings.agents.checkingAgent")} onClick={() => void checkAgain(agent)}>
          {t("settings.agents.checkAgain")}
        </Button>
      );
    default:
      return null;
  }
}

function splitPath(path: string): [string, string] {
  const index = Math.max(path.lastIndexOf("/"), path.lastIndexOf("\\"));
  return index < 0 ? ["", path] : [path.slice(0, index + 1), path.slice(index + 1)];
}

function PathValue({ path }: { path: string }) {
  const [folder, file] = splitPath(path);
  return (
    <Hint label={<span className="font-mono [overflow-wrap:anywhere]">{path}</span>}>
      <span tabIndex={0} className="flex min-w-0 font-mono text-[12px] whitespace-nowrap rounded-sm outline-none focus-ring">
        <span className="min-w-0 truncate">{folder}</span>
        <span className="flex-none">{file}</span>
      </span>
    </Hint>
  );
}

function ExecutableValue({ agent, configured }: { agent: AgentCatalogEntry; configured: string | null }) {
  const path = configured ?? agent.readiness.executablePath;

  if (!path) {
    return <span className="text-muted-foreground">{t("settings.executable.notFoundShort")}</span>;
  }

  return (
    <span className="grid min-w-0 gap-0.5">
      <PathValue path={path} />
      {configured && <span className="text-[11.5px] text-muted-foreground">{t("settings.executable.customPath")}</span>}
    </span>
  );
}

function hookDetail(agent: AgentCatalogEntry, problems: AgentProblem[]): string | null {
  if (problems.some((problem) => problem.id === "hooks") || !agent.hooks.message) {
    return null;
  }

  return displayTextToString(agent.hooks.message);
}

function AgentCard({ agent, configured, checking }: { agent: AgentCatalogEntry; configured: string | null; checking: boolean }) {
  const [changing, setChanging] = useState(false);
  const settings = useStore(settingsStore);
  const problems = agentProblems(agent);
  const status: ToolStatus = checking ? "checking" : problems.length === 0 ? "ready" : "attention";
  const detail = hookDetail(agent, problems);

  return (
    <ToolCard
      name={agent.displayName}
      version={agent.readiness.version}
      status={status}
      problems={problems.map((problem) => (
        <ProblemRow key={problem.id} tone={problem.severity} title={problem.title} detail={problem.detail} action={<ProblemFix agent={agent} problem={problem} checking={checking} />} />
      ))}
    >
      <DetailRow
        label={t("settings.agents.executable")}
        info={t("settings.agents.executableInfo", { agent: agent.displayName })}
        infoSubject={t("settings.agents.infoSubject", { agent: agent.displayName, setting: t("settings.agents.executable") })}
        action={
          <IconAction label={t("settings.agents.changeExecutable")} onClick={() => setChanging(true)}>
            <FolderOpen aria-hidden="true" />
          </IconAction>
        }
      >
        <ExecutableValue agent={agent} configured={configured} />
      </DetailRow>
      <DetailRow
        label={t("settings.agents.defaultModel")}
        info={t("settings.agents.defaultModelInfo", { agent: agent.displayName })}
        infoSubject={t("settings.agents.infoSubject", { agent: agent.displayName, setting: t("settings.agents.defaultModel") })}
      >
        <AgentModelPicker
          value={defaultChoice(agent.agentId, settings)}
          agentIds={[agent.agentId]}
          side="bottom"
          className="-ml-1.5"
          onChange={(choice) => void persistAgentModel(choice)}
        />
      </DetailRow>
      <DetailRow
        label={t("settings.agents.hooks")}
        info={t("settings.agents.hooksInfo", { agent: agent.displayName })}
        infoSubject={t("settings.agents.infoSubject", { agent: agent.displayName, setting: t("settings.agents.hooks") })}
        action={<RemoveHooksAction agent={agent} />}
      >
        <span className="grid gap-0.5">
          <span>{t(hookLabels[agent.hooks.status])}</span>
          {detail && <span className="text-[11.5px] text-muted-foreground">{detail}</span>}
        </span>
      </DetailRow>
      <ExecutableDialog agent={agent} configured={configured} open={changing} onClose={() => setChanging(false)} />
    </ToolCard>
  );
}

export function AgentSettings() {
  const state = useAgentCatalog();
  const settings = useStore(settingsStore);
  const agents = state.catalog?.agents ?? [];

  if (!state.catalog || (agents.length === 0 && state.error)) {
    return <CatalogPlaceholder state={state} />;
  }

  return (
    <div className="grid gap-8">
      {agents.map((agent) => (
        <AgentCard
          key={agent.agentId}
          agent={agent}
          configured={settings?.agents.find((path) => path.agentId === agent.agentId)?.executablePath ?? null}
          checking={state.checking.includes(agent.agentId)}
        />
      ))}
    </div>
  );
}

function lastChecked(agents: AgentCatalogEntry[]): string | null {
  const times = agents.map((agent) => agent.readiness.checkedAt).filter(Boolean).sort();
  return times.at(-1) ?? null;
}

export function AgentCheckStatus() {
  const state = useAgentCatalog();
  const agents = state.catalog?.agents ?? [];
  const [checkedHere, setCheckedHere] = useState<string | null>(null);
  const checked = [lastChecked(agents), checkedHere].filter((time): time is string => time !== null).sort().at(-1) ?? null;
  const busy = state.loading || state.checking.length > 0;

  const checkAll = () => {
    if (agents.length === 0) {
      void loadAgentCatalog();
      return;
    }
    void Promise.all(agents.map((agent) => checkAgent(agent.agentId))).then(
      () => setCheckedHere(new Date().toISOString()),
      (error: unknown) => toast.error(problemMessage(error, t("settings.agents.checkAllFailed")))
    );
  };

  return (
    <span className="flex items-center gap-1.5 text-[12px] text-muted-foreground">
      {checked && t("settings.agents.checkedAt", { time: relativeTime(checked) })}
      <IconAction label={t("settings.agents.checkAll")} disabled={busy} onClick={checkAll}>
        <RefreshCw aria-hidden="true" className={cn(busy && "animate-spin")} />
      </IconAction>
    </span>
  );
}
