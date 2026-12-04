import "./design/css/tokens.css";
import "./design/css/themes.css";
import "./design/css/base.css";
import "./styles/app.css";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { App } from "./app/App";
import { HostGate } from "./components/HostGate";
import { startAppearance } from "./features/appearance/appearanceStore";

startAppearance();

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <HostGate>
      <App />
    </HostGate>
  </StrictMode>
);
