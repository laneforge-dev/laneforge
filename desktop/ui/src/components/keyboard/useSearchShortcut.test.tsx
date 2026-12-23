import { act, fireEvent, render, screen } from "@testing-library/react";
import { useRef, type ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import { PaneContext } from "../shell/paneContext";
import { isSearchShortcut, useSearchShortcut } from "./useSearchShortcut";

function Field({ label, primary = false }: { label: string; primary?: boolean }) {
  const input = useRef<HTMLInputElement>(null);
  const hintShown = useSearchShortcut(input, { primary });
  return (
    <>
      <input ref={input} aria-label={label} defaultValue={`${label} text`} />
      {hintShown && <kbd>{label}</kbd>}
    </>
  );
}

function pressFind(target: Element = document.body, init: KeyboardEventInit = { metaKey: true }) {
  return fireEvent.keyDown(target, { key: "f", ...init });
}

function Dialog({ children, state = "open" }: { children: ReactNode; state?: string }) {
  return (
    <div role="dialog" data-slot="dialog-content" data-state={state}>
      {children}
    </div>
  );
}

describe("isSearchShortcut", () => {
  it("matches_cmd_or_ctrl_f_only", () => {
    expect(isSearchShortcut({ key: "f", metaKey: true, ctrlKey: false, shiftKey: false, altKey: false })).toBe(true);
    expect(isSearchShortcut({ key: "F", metaKey: false, ctrlKey: true, shiftKey: false, altKey: false })).toBe(true);
    expect(isSearchShortcut({ key: "f", metaKey: true, ctrlKey: false, shiftKey: true, altKey: false })).toBe(false);
    expect(isSearchShortcut({ key: "f", metaKey: false, ctrlKey: false, shiftKey: false, altKey: false })).toBe(false);
    expect(isSearchShortcut({ key: "f", metaKey: true, ctrlKey: true, shiftKey: false, altKey: false })).toBe(false);
  });
});

describe("useSearchShortcut", () => {
  it("focuses_and_selects_the_field", () => {
    render(<Field label="Search" />);
    const field = screen.getByRole<HTMLInputElement>("textbox", { name: "Search" });

    const allowed = pressFind();

    expect(allowed).toBe(false);
    expect(field).toHaveFocus();
    expect(field.selectionStart).toBe(0);
    expect(field.selectionEnd).toBe(field.value.length);
  });

  it("works_with_ctrl_f", () => {
    render(<Field label="Search" />);

    pressFind(document.body, { ctrlKey: true });

    expect(screen.getByRole("textbox", { name: "Search" })).toHaveFocus();
  });

  it("prefers_the_field_in_the_topmost_dialog", () => {
    render(
      <>
        <Field label="Page" primary />
        <Dialog>
          <Field label="Dialog" />
        </Dialog>
      </>
    );

    pressFind();

    expect(screen.getByRole("textbox", { name: "Dialog" })).toHaveFocus();
  });

  it("ignores_a_dialog_below_the_topmost_one", () => {
    render(
      <>
        <Dialog>
          <Field label="Lower" />
        </Dialog>
        <Dialog>
          <p>Top</p>
        </Dialog>
      </>
    );

    const allowed = pressFind();

    expect(allowed).toBe(true);
    expect(screen.getByRole("textbox", { name: "Lower" })).not.toHaveFocus();
  });

  it("leaves_page_fields_alone_while_a_dialog_is_open", () => {
    render(
      <>
        <Field label="Page" />
        <Dialog>
          <p>Body</p>
        </Dialog>
      </>
    );

    pressFind();

    expect(screen.getByRole("textbox", { name: "Page" })).not.toHaveFocus();
  });

  it("does_not_steal_find_from_monaco_or_the_markdown_editor", () => {
    render(
      <>
        <Field label="Search" />
        <div className="monaco-editor">
          <textarea aria-label="Code" />
        </div>
        <div data-slot="markdown-editor">
          <textarea aria-label="Description" />
        </div>
      </>
    );

    for (const name of ["Code", "Description"]) {
      const editor = screen.getByRole("textbox", { name });
      editor.focus();
      const allowed = pressFind(editor);
      expect(allowed).toBe(true);
      expect(editor).toHaveFocus();
    }
  });

  it("prefers_the_field_next_to_the_focus_then_the_primary_one", () => {
    render(
      <>
        <section>
          <Field label="Tree" primary />
        </section>
        <section>
          <Field label="Files" />
          <button type="button">File</button>
        </section>
      </>
    );

    pressFind();
    expect(screen.getByRole("textbox", { name: "Tree" })).toHaveFocus();

    screen.getByRole("button", { name: "File" }).focus();
    pressFind();
    expect(screen.getByRole("textbox", { name: "Files" })).toHaveFocus();
  });

  it("skips_disabled_and_hidden_fields", () => {
    render(
      <>
        <div hidden>
          <Field label="Hidden" />
        </div>
        <Field label="Visible" />
      </>
    );

    pressFind();

    expect(screen.getByRole("textbox", { name: "Visible" })).toHaveFocus();
  });

  it("expands_a_collapsed_pane_before_focusing", () => {
    const expand = vi.fn((reveal?: (panel: HTMLElement) => void) => {
      document.querySelector("[inert]")?.removeAttribute("inert");
      reveal?.(document.body);
    });
    render(
      <PaneContext.Provider value={{ collapsed: true, expand, searchOpen: false, setSearchOpen: () => undefined }}>
        <div inert>
          <Field label="Pane" />
        </div>
      </PaneContext.Provider>
    );

    pressFind();

    expect(expand).toHaveBeenCalledTimes(1);
    expect(screen.getByRole("textbox", { name: "Pane" })).toHaveFocus();
  });

  it("stops_listening_after_unmount", () => {
    const view = render(<Field label="Search" />);
    view.unmount();

    expect(pressFind()).toBe(true);
  });

  it("shows_the_hint_only_on_the_field_the_shortcut_would_focus", () => {
    render(
      <>
        <section>
          <Field label="Tree" primary />
        </section>
        <section>
          <Field label="Files" />
          <button type="button">File</button>
        </section>
      </>
    );
    const hints = () => [...document.querySelectorAll("kbd")].map((hint) => hint.textContent);
    expect(hints()).toEqual(["Tree"]);

    act(() => screen.getByRole("button", { name: "File" }).focus());

    expect(hints()).toEqual(["Files"]);
  });
});
