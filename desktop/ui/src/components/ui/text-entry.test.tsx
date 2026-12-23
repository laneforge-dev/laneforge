import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { Input } from "./input";
import { Textarea } from "./textarea";

describe("text entry defaults", () => {
  it.each([
    ["input", <Input aria-label="input" />],
    ["textarea", <Textarea aria-label="textarea" />]
  ])("disables automatic text correction for %s", (label, element) => {
    render(element);

    const field = screen.getByLabelText(label);
    expect(field).toHaveAttribute("autocapitalize", "none");
    expect(field).toHaveAttribute("autocorrect", "off");
    expect(field).toHaveAttribute("spellcheck", "false");
  });

  it.each([
    ["input", <Input aria-label="input" spellCheck autoCorrect="on" />],
    ["textarea", <Textarea aria-label="textarea" spellCheck autoCorrect="on" />]
  ])("lets %s opt in to spell checking", (label, element) => {
    render(element);

    const field = screen.getByLabelText(label);
    expect(field).toHaveAttribute("spellcheck", "true");
    expect(field).toHaveAttribute("autocorrect", "on");
  });
});
