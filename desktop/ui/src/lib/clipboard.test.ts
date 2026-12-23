import { afterEach, describe, expect, it, vi } from "vitest";
import { copyText } from "./clipboard";

function setClipboard(value: unknown): void {
  Object.defineProperty(navigator, "clipboard", { value, configurable: true });
}

function setCopyCommand(result: boolean | Error): ReturnType<typeof vi.fn> {
  const execCommand = vi.fn(() => {
    if (result instanceof Error) {
      throw result;
    }
    return result;
  });
  Object.defineProperty(document, "execCommand", { value: execCommand, configurable: true });
  return execCommand;
}

describe("copyText", () => {
  afterEach(() => {
    setClipboard(undefined);
    setCopyCommand(false);
  });

  it("uses the clipboard API when it works", async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    setClipboard({ writeText });
    const execCommand = setCopyCommand(true);

    await expect(copyText("lf/checkout")).resolves.toBe(true);
    expect(writeText).toHaveBeenCalledWith("lf/checkout");
    expect(execCommand).not.toHaveBeenCalled();
  });

  it("falls back to the copy command when the clipboard API is refused", async () => {
    setClipboard({ writeText: vi.fn().mockRejectedValue(new DOMException("denied", "NotAllowedError")) });
    const execCommand = setCopyCommand(true);
    const button = document.createElement("button");
    document.body.appendChild(button);
    button.focus();

    await expect(copyText("/tmp/lane")).resolves.toBe(true);
    expect(execCommand).toHaveBeenCalledWith("copy");
    expect(document.querySelector("textarea")).toBeNull();
    expect(document.activeElement).toBe(button);
    button.remove();
  });

  it("falls back to the copy command when there is no clipboard API", async () => {
    setClipboard(undefined);
    setCopyCommand(true);

    await expect(copyText("/tmp/lane")).resolves.toBe(true);
  });

  it("reports a failure only when every way fails", async () => {
    setClipboard({ writeText: vi.fn().mockRejectedValue(new Error("denied")) });
    setCopyCommand(new Error("unsupported"));

    await expect(copyText("/tmp/lane")).resolves.toBe(false);
  });
});
