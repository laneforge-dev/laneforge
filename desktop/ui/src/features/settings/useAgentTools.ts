import { useCallback, useEffect, useRef, useState } from "react";
import type { AgentTools } from "../../api/types/settings";
import { requireClient } from "../../state/stores";

export interface AgentToolsState {
  checking: boolean;
  tools: AgentTools | null;
}

export function useAgentTools() {
  const [state, setState] = useState<AgentToolsState>({ checking: true, tools: null });
  const latest = useRef(0);

  const refresh = useCallback(async () => {
    const request = ++latest.current;
    setState((current) => ({ ...current, checking: true }));
    let tools: AgentTools | null = null;
    try {
      tools = await requireClient().getAgentTools();
    } catch {
      tools = null;
    }

    if (request === latest.current) {
      setState({ checking: false, tools });
    }
  }, []);

  useEffect(() => {
    void refresh();
    return () => {
      latest.current++;
    };
  }, [refresh]);

  return { ...state, refresh };
}
