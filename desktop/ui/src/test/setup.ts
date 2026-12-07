import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { afterEach, vi } from "vitest";

vi.mock("@/features/agent/timeline/tools/loadSyntaxTokenizer", () => ({
  loadSyntaxTokenizer: vi.fn(() => Promise.resolve(null))
}));

if (!Element.prototype.scrollIntoView) {
  Element.prototype.scrollIntoView = () => undefined;
}

afterEach(() => {
  cleanup();
  window.location.hash = "";
});
