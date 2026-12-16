import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { afterEach, beforeEach, vi } from "vitest";
import { agentCatalogStore, initialAgentCatalogState, resetHooksAnnouncement } from "../features/agentCatalog/agentCatalogStore";
import { agentEventsStore, agentHistoryStore } from "../state/stores";
import { agentCatalog } from "./fixtures";

vi.mock("@/features/syntax/loadSyntaxTokenizer", () => ({
  loadSyntaxTokenizer: vi.fn(() => Promise.resolve(null))
}));

if (!Element.prototype.scrollIntoView) {
  Element.prototype.scrollIntoView = () => undefined;
}

beforeEach(() => {
  resetHooksAnnouncement();
  agentCatalogStore.set({ ...initialAgentCatalogState, catalog: agentCatalog(), loaded: true });
});

afterEach(() => {
  cleanup();
  agentEventsStore.set({});
  agentHistoryStore.set({});
  window.location.hash = "";
});
