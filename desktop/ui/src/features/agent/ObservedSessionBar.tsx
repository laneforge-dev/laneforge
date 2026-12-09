import type { AgentSession } from "../../api/types/agents";
import { PluginFixButton } from "../plugins/PluginFixButton";
import { pluginFor, usePlugins } from "../plugins/pluginsStore";
import { UsageLimitsIndicator } from "../usageLimits/UsageLimitsIndicator";
import { ContinueButton } from "./ContinueButton";
import { observedSessionMessage } from "./observedSessionMessage";

interface ObservedSessionBarProps {
  session: AgentSession;
}

export function ObservedSessionBar({ session }: ObservedSessionBarProps) {
  const plugins = usePlugins();
  const plugin = pluginFor(plugins, session.vendor);
  const message = observedSessionMessage(session, plugin);

  return (
    <div className="mx-[clamp(16px,2.5vw,32px)] mb-4 flex flex-wrap items-center justify-between gap-x-4 gap-y-2 rounded-[var(--r-md)] border border-line-strong bg-raised p-3">
      <p className="min-w-[200px] flex-1 text-muted-foreground">{message.text}</p>
      <div className="flex flex-none flex-wrap items-center gap-2">
        {message.offerFix && plugin && <PluginFixButton plugin={plugin} />}
        <UsageLimitsIndicator vendor={session.vendor} />
        <ContinueButton session={session} />
      </div>
    </div>
  );
}
