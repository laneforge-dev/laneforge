import { useCallback, useEffect, useRef, useState } from "react";
import { formatProblem, t } from "@/i18n";
import { ApiError } from "../../api/apiError";
import type { GetLaneTokensResponse, LaneTokensQuery } from "../../api/types/laneTokens";
import { useStore } from "../../state/createStore";
import { agentsStore, requireClient } from "../../state/stores";

const repositoryUsageRefreshDelay = 1_000;

interface RepositoryUsageState {
  response: GetLaneTokensResponse | null;
  loading: boolean;
  error: string | null;
}

function usageProblem(error: unknown): string {
  return error instanceof ApiError ? formatProblem(error) : t("repositories.usage.loadFailed");
}

export function useRepositoryUsage(query: LaneTokensQuery): RepositoryUsageState & { retry: () => void } {
  const [state, setState] = useState<RepositoryUsageState>({ response: null, loading: true, error: null });
  const agents = useStore(agentsStore);
  const request = useRef(0);
  const key = `${query.repositoryId ?? ""}|${query.agent ?? ""}|${query.from}`;
  const latest = useRef(query);
  latest.current = query;

  const load = useCallback((keep: boolean) => {
    const id = ++request.current;
    setState((current) => ({ response: keep ? current.response : null, loading: true, error: null }));
    void (async () => {
      try {
        const response = await requireClient().getLaneTokens(latest.current);
        if (id === request.current) {
          setState({ response, loading: false, error: null });
        }
      } catch (error) {
        if (id === request.current) {
          setState((current) => ({ response: keep ? current.response : null, loading: false, error: usageProblem(error) }));
        }
      }
    })();
  }, []);

  useEffect(() => {
    load(false);
  }, [key, load]);

  const seenAgents = useRef(agents);
  const timer = useRef<number | null>(null);
  useEffect(() => {
    if (seenAgents.current === agents || timer.current !== null) {
      return;
    }

    seenAgents.current = agents;
    timer.current = window.setTimeout(() => {
      timer.current = null;
      load(true);
    }, repositoryUsageRefreshDelay);
  }, [agents, load]);

  useEffect(
    () => () => {
      if (timer.current !== null) {
        window.clearTimeout(timer.current);
        timer.current = null;
      }
    },
    []
  );

  return { ...state, retry: () => load(false) };
}
