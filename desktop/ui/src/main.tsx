import "./design/css/tokens.css";
import "./design/css/themes.css";
import "./design/css/base.css";
import "./styles/app.css";
import "./lib/inputModality";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { App } from "./app/App";
import { registerFeatures } from "./app/registerFeatures";
import { handleServerEvent } from "./app/serverEvents/handleServerEvent";
import { AppErrorBoundary } from "./components/shell/AppErrorBoundary";
import { HostGate } from "./components/shell/HostGate";
import { startAppearance } from "./domain/appearance/appearanceStore";
import { startLocale } from "./i18n";
import { startFocusRescue } from "./lib/focusRescue";
import { restoreLastRoute } from "./router/navigationService";

startLocale();
restoreLastRoute();
startAppearance();
registerFeatures();
startFocusRescue();

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <AppErrorBoundary>
      <HostGate onServerEvent={handleServerEvent}>
        <App />
      </HostGate>
    </AppErrorBoundary>
  </StrictMode>
);
