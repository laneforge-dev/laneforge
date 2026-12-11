import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { afterEach, vi } from "vitest";
import { agentEventsStore, agentHistoryStore } from "../state/stores";

vi.mock("@/features/syntax/loadSyntaxTokenizer", () => ({
  loadSyntaxTokenizer: vi.fn(() => Promise.resolve(null))
}));

if (!Element.prototype.scrollIntoView) {
  Element.prototype.scrollIntoView = () => undefined;
}

afterEach(() => {
  cleanup();
  agentEventsStore.set({});
  agentHistoryStore.set({});
  window.location.hash = "";
});
