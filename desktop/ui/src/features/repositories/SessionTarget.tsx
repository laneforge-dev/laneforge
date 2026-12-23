import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { EmptyState } from "../../components/EmptyState";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { laneRoute } from "../../router/route";
import { navigate, replaceRoute } from "../../router/useRoute";
import { Topbar } from "../../components/shell/Topbar";
import type { AgentSession } from "../../api/types/agents";
import { refreshRadar, storeAgent } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { agentsStore, radarStore, repositoriesStore, requireClient } from "../../state/stores";
import { folderName } from "../../lib/format";
import { addRepositoryAndImport, importAndReport } from "../../domain/repositories/importSessions";
import { sessionLane } from "../../domain/lanes/laneModel";
import { t } from "@/i18n";

const pendingSessions = new Map<string, Promise<AgentSession>>();

function loadSession(id: string): Promise<AgentSession> {
  const pending = pendingSessions.get(id);
  if (pending) {
    return pending;
  }

  const request = requireClient()
    .getAgent(id)
    .finally(() => pendingSessions.delete(id));
  pendingSessions.set(id, request);
  return request;
}

interface SessionTargetProps {
  id: string;
  event: number | null;
}

export function SessionTarget({ id, event }: SessionTargetProps) {
  const session = useStore(agentsStore)[id];
  const repositories = useStore(repositoriesStore);
  const radar = useStore(radarStore);
  const [missing, setMissing] = useState(false);
  const [busyScreen, setBusyScreen] = useState<"unregistered" | "notImported" | null>(null);
  const [refreshed, setRefreshed] = useState<string | null>(null);
  const target = session ? sessionLane(session, repositories, radar) : null;
  const laneKey = target?.kind === "lane" ? `${target.repositoryId}/${target.laneId}` : null;
  const ready = target?.kind === "lane" && (target.known || refreshed === target.repositoryId);

  useEffect(() => {
    if (session) {
      return;
    }

    let current = true;
    setMissing(false);
    loadSession(id)
      .then(storeAgent)
      .catch(() => current && setMissing(true));
    return () => {
      current = false;
    };
  }, [id, session === undefined]);

  useEffect(() => {
    if (target?.kind !== "lane") {
      return;
    }

    if (ready) {
      replaceRoute({ ...laneRoute(target.repositoryId, target.laneId), run: id, ...(event === null ? {} : { event }) });
      return;
    }

    const repositoryId = target.repositoryId;
    void refreshRadar(repositoryId)
      .catch(() => undefined)
      .finally(() => setRefreshed(repositoryId));
  }, [laneKey, ready, event, id]);

  if (!session) {
    return missing ? (
      <div className="flex min-h-0 flex-1 flex-col">
        <Topbar title={t("repositories.sessionTarget.title")} />
        <EmptyState
          title={t("repositories.sessionTarget.notFound")}
          body={t("repositories.sessionTarget.notFoundBody")}
          action={
            <>
              <Button size="sm" onClick={() => navigate({ name: "home" })}>
                {t("repositories.sessionTarget.openHome")}
              </Button>
              <Button size="sm" variant="outline" onClick={() => navigate({ name: "repositories", repositoryId: null })}>
                {t("repositories.sessionTarget.openRepositories")}
              </Button>
            </>
          }
        />
      </div>
    ) : (
      <div className="relative h-full">
        <LoadingOverlay label={t("repositories.sessionTarget.opening")} />
      </div>
    );
  }

  if (target?.kind !== "unregistered" && target?.kind !== "notImported") {
    return (
      <div className="relative h-full">
        <LoadingOverlay label={t("repositories.sessionTarget.opening")} />
      </div>
    );
  }

  const keys = session.externalSessionId ? [{ agentId: session.agentId, externalSessionId: session.externalSessionId }] : [];
  const adding = busyScreen !== null;
  const run = async (work: () => Promise<unknown>) => {
    setBusyScreen(target.kind);
    try {
      await work();
    } finally {
      setBusyScreen(null);
    }
  };

  if ((busyScreen ?? target.kind) === "notImported" && target.kind === "notImported") {
    const repository = repositories.find((candidate) => candidate.id === target.repositoryId);
    return (
      <EmptyState
        title={t("repositories.sessionTarget.importTitle")}
        body={
          <>
            {t("repositories.sessionTarget.importBody", { location: repository?.name ?? folderName(session.cwd) })}{" "}
            <Button
              variant="link"
              size="xs"
              className="min-h-0 px-0"
              onClick={() => void run(() => importAndReport(keys))}
              disabled={keys.length === 0}
              loading={adding}
              loadingLabel={t("repositories.sessionTarget.importing")}
            >
              {t("repositories.sessionTarget.import")}
            </Button>
          </>
        }
      />
    );
  }

  return (
    <EmptyState
      title={t("repositories.sessionTarget.addTitle")}
      body={
        <>
          {t("repositories.sessionTarget.addBody", { path: session.cwd })}{" "}
          <Button
            variant="link"
            size="xs"
            className="min-h-0 px-0"
            onClick={() => void run(() => addRepositoryAndImport(session.cwd, keys))}
            loading={adding}
            loadingLabel={t("repositories.sessionTarget.adding")}
          >
            {t("repositories.importSessions.addAndImport")}
          </Button>
        </>
      }
    />
  );
}
