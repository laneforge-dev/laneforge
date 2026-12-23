import type { AgentSession } from "../../api/types/agents";
import { agentEntry, useAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import { InstallHooksButton } from "../../components/agents/InstallHooksButton";
import { UsageLimitsIndicator } from "../../components/usageLimits/UsageLimitsIndicator";
import { ContinueButton } from "../../components/agents/ContinueButton";
import { Callout } from "../../components/Callout";
import { observedSessionMessage } from "./observedSessionMessage";

interface ObservedSessionBarProps {
  session: AgentSession;
}

export function ObservedSessionBar({ session }: ObservedSessionBarProps) {
  const catalog = useAgentCatalog();
  const agent = agentEntry(session.agentId, catalog);
  const message = observedSessionMessage(session, agent);

  return (
    <Callout
      className="mx-[clamp(16px,2.5vw,32px)] mb-4 flex-none items-center"
      action={
        <>
          {message.offerFix && agent && <InstallHooksButton agent={agent} />}
          <UsageLimitsIndicator agentId={session.agentId} />
          <ContinueButton session={session} />
        </>
      }
    >
      {message.text}
    </Callout>
  );
}
