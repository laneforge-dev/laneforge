import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { keyLabel } from "@/lib/keys";
import { ChatHelpDialog } from "./ChatHelpDialog";

describe("ChatHelpDialog", () => {
  it("names_the_keys_the_composer_really_uses", () => {
    render(<ChatHelpDialog open onOpenChange={vi.fn()} />);

    expect(screen.getByText("Send the message").previousElementSibling).toHaveTextContent(keyLabel({ key: "↩", mod: true }));
    expect(screen.getByText("New line").previousElementSibling).toHaveTextContent(/^↩$/);
  });
});
