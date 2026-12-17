import { useEffect, useState } from "react";
import { Button } from "@/components/ui/button";
import { EmptyState } from "../../components/EmptyState";
import { LoadingOverlay } from "../../components/LoadingOverlay";
import { laneRoute } from "../../router/route";
import { replaceRoute } from "../../router/useRoute";
import { refreshRadar, storeAgent } from "../../state/actions";
import { useStore } from "../../state/createStore";
import { agentsStore, radarStore, repositoriesStore, requireClient } from "../../state/stores";
import { folderName } from "../../lib/format";
import { addRepositoryAndImport, importAndReport } from "./importSessions";
import { sessionLane } from "./laneModel";
import { BusyLabel } from "../../components/BusyLabel";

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

    setMissing(false);
    requireClient()
      .getAgent(id)
      .then(storeAgent)
      .catch(() => setMissing(true));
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
      <EmptyState title="Session not found" body="This session no longer exists. It may have been removed." />
    ) : (
      <div className="relative h-full">
        <LoadingOverlay label="Opening the lane…" />
      </div>
    );
  }

  if (target?.kind !== "unregistered" && target?.kind !== "notImported") {
    return (
      <div className="relative h-full">
        <LoadingOverlay label="Opening the lane…" />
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
        title="Import this session to open it"
        body={`This session ran in ${repository?.name ?? folderName(session.cwd)}, but it was not started in Laneforge or imported. Laneforge only shows sessions you start here or import.`}
        action={
          <Button onClick={() => void run(() => importAndReport(keys))} disabled={adding || keys.length === 0}>
            <BusyLabel busy={adding} label="Import session" busyLabel="Importing…" />
          </Button>
        }
      />
    );
  }

  return (
    <EmptyState
      title="Add this repository to open it"
      body={`${session.cwd} is not in a registered repository. Laneforge only shows work in repositories you add.`}
      action={
        <Button onClick={() => void run(() => addRepositoryAndImport(session.cwd, keys))} disabled={adding}>
          <BusyLabel busy={adding} label="Add repository and import" busyLabel="Adding…" />
        </Button>
      }
    />
  );
}
