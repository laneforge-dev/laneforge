import { useState } from "react";
import { toast } from "sonner";
import { Unplug } from "lucide-react";
import type { AgentCatalogEntry } from "../../api/types/agentCatalog";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { t } from "@/i18n";
import { removeAgentHooks, useAgentCatalog } from "../../domain/agentCatalog/agentCatalogStore";
import { problemMessage } from "./errorMessages";
import { IconAction } from "@/components/IconAction";

const removable = new Set(["Installed", "Untrusted", "Outdated"]);

async function remove(agent: AgentCatalogEntry) {
  try {
    await removeAgentHooks(agent.agentId);
  } catch (error) {
    toast.error(problemMessage(error, t("hooks.remove.failed", { agent: agent.displayName })));
  }
}

export function RemoveHooksAction({ agent }: { agent: AgentCatalogEntry }) {
  const { removing } = useAgentCatalog();
  const [confirming, setConfirming] = useState(false);
  if (!removable.has(agent.hooks.status)) {
    return null;
  }

  return (
    <>
      <IconAction label={t("settings.agents.removeHooks")} disabled={removing.includes(agent.agentId)} onClick={() => setConfirming(true)}>
        <Unplug aria-hidden="true" />
      </IconAction>
      <ConfirmDialog
        open={confirming}
        title={t("hooks.remove.title", { agent: agent.displayName })}
        body={t("hooks.remove.body")}
        detail={
          <ul className="list-disc space-y-1 pl-5 text-muted-foreground">
            <li>{t("hooks.remove.consequence.terminal", { agent: agent.displayName })}</li>
            <li>{t("hooks.remove.consequence.viewOnly")}</li>
            <li>{t("hooks.remove.consequence.managed")}</li>
          </ul>
        }
        confirmLabel={t("hooks.remove.confirm")}
        tone="danger"
        onConfirm={() => {
          setConfirming(false);
          void remove(agent);
        }}
        onCancel={() => setConfirming(false)}
      />
    </>
  );
}
