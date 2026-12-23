import "@testing-library/jest-dom/vitest";
import { cleanup, configure } from "@testing-library/react";
import { afterEach, beforeEach, vi } from "vitest";
import { registerFeatures } from "../app/registerFeatures";
import { agentCatalogStore, initialAgentCatalogState, resetHooksAnnouncement } from "../domain/agentCatalog/agentCatalogStore";
import { draftsStore } from "../domain/drafts/drafts";
import { agentEventsStore, agentHistoryStore } from "../state/stores";
import { agentCatalog, agentModels } from "./fixtures";
import { agentModelsStore } from "../domain/agentModels/agentModels";
import { forgetModelChoice } from "../domain/agentModels/lastModelChoice";

configure({ asyncUtilTimeout: 3_000 });
registerFeatures();

vi.mock("@/domain/syntax/loadSyntaxTokenizer", () => ({
  loadSyntaxTokenizer: vi.fn(() => Promise.resolve(null))
}));

if (!Element.prototype.scrollIntoView) {
  Element.prototype.scrollIntoView = () => undefined;
}

if (!Element.prototype.hasPointerCapture) {
  Element.prototype.hasPointerCapture = () => false;
  Element.prototype.setPointerCapture = () => undefined;
  Element.prototype.releasePointerCapture = () => undefined;
}

if (typeof ResizeObserver === "undefined") {
  vi.stubGlobal(
    "ResizeObserver",
    class {
      observe() {}
      unobserve() {}
      disconnect() {}
    }
  );
}

beforeEach(() => {
  resetHooksAnnouncement();
  agentCatalogStore.set({ ...initialAgentCatalogState, catalog: agentCatalog(), loaded: true });
  agentModelsStore.set({ agents: agentModels(), loading: false, refreshing: false });
  forgetModelChoice();
});

afterEach(() => {
  cleanup();
  agentEventsStore.set({});
  agentHistoryStore.set({});
  draftsStore.set({});
  window.location.hash = "";
});
