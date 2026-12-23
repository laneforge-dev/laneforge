import { ServerEventTypes } from "../../../api/types/serverEvents";
import type { SettingsChanged } from "../../../api/types/settings";
import { loadAgentModels } from "../../../domain/agentModels/agentModels";
import { runIsolated } from "../../../lib/runIsolated";
import { refreshSettings } from "../../../state/actions";
import { parseEventData, type ServerEventHandler } from "../serverEventHandler";

export const settingsChangedHandler: ServerEventHandler = {
  type: ServerEventTypes.settingsChanged,
  handle: (event) => {
    runIsolated("Settings refresh", refreshSettings);
    if (parseEventData<SettingsChanged>(event)?.group === "agents") {
      runIsolated("Agent model refresh", loadAgentModels);
    }
  }
};
