import { describe, expect, it } from "vitest";
import { session } from "../../test/fixtures";
import { observedCardLabel } from "./observedCardLabel";

describe("observedCardLabel", () => {
  it("label_should_say_connected_for_connected_session", () => {
    expect(observedCardLabel(session({ kind: "Observed", status: "Running", isConnected: true }))).toBe("Connected · running in your terminal");
  });

  it("label_should_say_not_connected_for_running_session", () => {
    expect(observedCardLabel(session({ kind: "Observed", status: "Running" }))).toBe("View only · not connected");
  });

  it("label_should_say_ended_for_stopped_session", () => {
    expect(observedCardLabel(session({ kind: "Observed", status: "Stopped" }))).toBe("Ended in your terminal");
  });
});
