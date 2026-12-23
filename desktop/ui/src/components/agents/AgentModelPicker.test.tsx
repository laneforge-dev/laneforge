import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { connectFakeHost } from "../../test/fakeHost";
import { agentModels } from "../../test/fixtures";
import { agentModelsStore, type ModelChoice } from "../../domain/agentModels/agentModels";
import { forgetModelChoice, lastModelChoice, lastModelChoiceKey, rememberModelChoice } from "../../domain/agentModels/lastModelChoice";
import { AgentModelPicker, chipLabel, levelAt, pickerAgents } from "./AgentModelPicker";
import { openActiveModelPicker } from "./modelPickerShortcut";

function Harness({ initial, agentIds, onChange }: { initial: ModelChoice; agentIds?: string[]; onChange?: (choice: ModelChoice) => void }) {
  const [value, setValue] = useState(initial);
  return (
    <AgentModelPicker
      value={value}
      agentIds={agentIds}
      shortcut
      onChange={(next) => {
        setValue(next);
        onChange?.(next);
      }}
    />
  );
}

const claudeDefault: ModelChoice = { agentId: "claude-code", model: null, effort: null };

async function openPicker() {
  await userEvent.click(screen.getByTestId("agent-model-picker"));
  return screen.findByRole("dialog", { name: "Agents and models" });
}

async function openAgent(name: string) {
  await userEvent.click(screen.getByRole("menuitem", { name }));
  return screen.findByRole("menu", { name });
}

async function expectClosed() {
  await waitFor(() => expect(screen.queryByRole("dialog", { name: "Agents and models" })).not.toBeInTheDocument());
}

describe("AgentModelPicker", () => {
  beforeEach(() => forgetModelChoice());

  it("chip_should_show_default_for_the_agents_own_default", () => {
    render(<Harness initial={claudeDefault} />);

    expect(screen.getByTestId("agent-model-picker")).toHaveAccessibleName("Agent and model: Claude · Default");
    expect(chipLabel({ agentId: "codex", model: "gpt-6-luna", effort: null }, agentModels(), () => "Codex")).toBe("Codex · GPT-6-Luna");
  });

  it("chip_should_name_the_effort", () => {
    expect(chipLabel({ agentId: "codex", model: "gpt-6-luna", effort: "low" }, agentModels(), () => "Codex")).toBe("Codex · GPT-6-Luna · Low");
    expect(chipLabel({ agentId: "claude-code", model: null, effort: null }, agentModels(), () => "Claude")).toBe("Claude · Default");
  });

  it("chip_should_keep_the_model_version_next_to_the_agent_name", () => {
    render(<Harness initial={{ agentId: "claude-code", model: "claude-opus-5-5", effort: null }} />);

    const chip = screen.getByTestId("agent-model-picker");
    expect(chip).toHaveTextContent("Claude·Opus 5.5");
    expect(chip).not.toHaveTextContent("Claude Code");
    expect(chipLabel({ agentId: "claude-code", model: "claude-sonnet-5-5", effort: null }, [])).toBe("Claude · Sonnet 5.5");
  });

  it("menu_should_show_default_then_one_row_per_agent", async () => {
    render(<Harness initial={claudeDefault} />);
    const menu = await openPicker();

    const defaultRow = within(menu).getByRole("menuitemradio", { name: /^Default/ });
    expect(defaultRow).toHaveTextContent("DefaultClaude");
    expect(defaultRow).not.toHaveTextContent("Opus");
    expect(defaultRow).toHaveAttribute("aria-checked", "true");
    expect(within(menu).getAllByRole("menuitem").map((item) => item.textContent)).toEqual(["Claude", "Codex", "Reload models"]);
  });

  it("agent_row_should_open_a_submenu_with_its_models", async () => {
    render(<Harness initial={{ agentId: "claude-code", model: "sonnet", effort: null }} />);
    await openPicker();

    const claude = await openAgent("Claude");
    const options = within(claude).getAllByRole("menuitemradio");
    expect(options.map((option) => option.textContent)).toEqual(["Opus 5.5", "Sonnet 5.5", "Haiku 5.5"]);
    expect(within(claude).getByRole("menuitemradio", { name: "Sonnet 5.5" })).toHaveAttribute("aria-checked", "true");
    expect(within(claude).getByRole("menuitemradio", { name: "Opus 5.5" })).toHaveAttribute("aria-checked", "false");
  });

  it("agent_ids_should_limit_the_menu_to_one_agent", async () => {
    render(<Harness initial={claudeDefault} agentIds={["claude-code"]} />);
    const menu = await openPicker();

    expect(within(menu).queryByRole("menuitem", { name: "Codex" })).not.toBeInTheDocument();
    expect(within(menu).getByRole("menuitem", { name: "Claude" })).toBeInTheDocument();
  });

  it("picking_a_codex_model_should_switch_the_agent_close_and_remember_it", async () => {
    const onChange = vi.fn();
    render(<Harness initial={claudeDefault} onChange={onChange} />);
    await openPicker();

    await userEvent.click(within(await openAgent("Codex")).getByRole("menuitemradio", { name: "GPT-6-Luna" }));

    expect(onChange).toHaveBeenLastCalledWith({ agentId: "codex", model: "gpt-6-luna", effort: null });
    await expectClosed();
    expect(lastModelChoice()).toEqual({ agentId: "codex", model: "gpt-6-luna", effort: null });
    expect(JSON.parse(window.localStorage.getItem(lastModelChoiceKey) ?? "null")).toEqual({ agentId: "codex", model: "gpt-6-luna", effort: null });

    const menu = await openPicker();
    const defaultRow = within(menu).getByRole("menuitemradio", { name: /^Default/ });
    expect(defaultRow).toHaveTextContent("GPT-6-Luna · Codex");
    expect(defaultRow).toHaveAttribute("aria-checked", "true");
    expect(within(await openAgent("Codex")).getByRole("menuitemradio", { name: "GPT-6-Luna" })).toHaveAttribute("aria-checked", "true");
  });

  it("default_should_apply_the_remembered_choice", async () => {
    rememberModelChoice({ agentId: "codex", model: "gpt-6-luna", effort: "high" });
    const onChange = vi.fn();
    render(<Harness initial={{ agentId: "claude-code", model: "sonnet", effort: null }} onChange={onChange} />);
    const menu = await openPicker();

    const defaultRow = within(menu).getByRole("menuitemradio", { name: /^Default/ });
    expect(defaultRow).toHaveAttribute("aria-checked", "false");
    await userEvent.click(defaultRow);

    expect(onChange).toHaveBeenLastCalledWith({ agentId: "codex", model: "gpt-6-luna", effort: "high" });
    await expectClosed();
  });

  it("default_should_fall_back_to_the_shown_agent_when_the_remembered_one_is_hidden", async () => {
    rememberModelChoice({ agentId: "codex", model: "gpt-6-luna", effort: null });
    const onChange = vi.fn();
    render(<Harness initial={{ agentId: "claude-code", model: "sonnet", effort: null }} agentIds={["claude-code"]} onChange={onChange} />);
    const menu = await openPicker();

    const defaultRow = within(menu).getByRole("menuitemradio", { name: /^Default/ });
    expect(defaultRow).toHaveTextContent("DefaultClaude");
    await userEvent.click(defaultRow);

    expect(onChange).toHaveBeenLastCalledWith({ agentId: "claude-code", model: null, effort: null });
  });

  it("effort_slider_should_show_supported_levels_keep_the_menu_open_and_hide_without_effort", async () => {
    const onChange = vi.fn();
    render(<Harness initial={{ agentId: "claude-code", model: "opus", effort: "max" }} onChange={onChange} />);
    const menu = await openPicker();

    const slider = within(menu).getByRole("slider", { name: "Reasoning effort" });
    expect(slider).toHaveAttribute("aria-valuetext", "Max");
    expect(slider).toHaveAttribute("aria-valuemax", "3");
    expect([...slider.querySelectorAll("[data-level]")].map((dot) => dot.getAttribute("data-level"))).toEqual(["low", "medium", "high", "max"]);

    await userEvent.click(slider.querySelector('[data-level="medium"]')!);
    expect(onChange).toHaveBeenLastCalledWith({ agentId: "claude-code", model: "opus", effort: "medium" });
    expect(screen.getByRole("dialog", { name: "Agents and models" })).toBeInTheDocument();
    expect(within(menu).getByText("Medium")).toBeInTheDocument();

    slider.focus();
    await userEvent.keyboard("{ArrowLeft}");
    expect(onChange).toHaveBeenLastCalledWith({ agentId: "claude-code", model: "opus", effort: "low" });
    await userEvent.keyboard("{End}");
    expect(onChange).toHaveBeenLastCalledWith({ agentId: "claude-code", model: "opus", effort: "max" });
    expect(screen.getByRole("dialog", { name: "Agents and models" })).toBeInTheDocument();

    await userEvent.click(within(await openAgent("Claude")).getByRole("menuitemradio", { name: "Sonnet 5.5" }));
    expect(onChange).toHaveBeenLastCalledWith({ agentId: "claude-code", model: "sonnet", effort: null });
    await expectClosed();
    const reopened = await openPicker();
    expect(within(reopened).getByRole("slider", { name: "Reasoning effort" })).toHaveAttribute("aria-valuetext", "Default");
    expect(within(reopened).getByRole("slider", { name: "Reasoning effort" })).toHaveAttribute("aria-valuemax", "2");

    await userEvent.click(within(await openAgent("Claude")).getByRole("menuitemradio", { name: "Haiku 5.5" }));
    await expectClosed();
    expect(within(await openPicker()).queryByRole("slider", { name: "Reasoning effort" })).not.toBeInTheDocument();
  });

  it("keyboard_should_open_a_submenu_pick_with_enter_and_close_with_escape", async () => {
    const onChange = vi.fn();
    render(<Harness initial={claudeDefault} onChange={onChange} />);
    await openPicker();

    await userEvent.keyboard("{ArrowDown}{ArrowDown}");
    expect(screen.getByRole("menuitem", { name: "Claude" })).toHaveFocus();
    await userEvent.keyboard("{ArrowRight}");
    await screen.findByRole("menu", { name: "Claude" });
    await waitFor(() => expect(screen.getByRole("menuitemradio", { name: "Opus 5.5" })).toHaveFocus());
    await userEvent.keyboard("{ArrowDown}{Enter}");
    expect(onChange).toHaveBeenLastCalledWith({ agentId: "claude-code", model: "sonnet", effort: null });
    await expectClosed();

    await openPicker();
    await userEvent.keyboard("{Escape}");
    await expectClosed();
  });

  it("shortcut_should_open_the_most_recently_mounted_picker", async () => {
    render(<Harness initial={claudeDefault} />);

    expect(openActiveModelPicker()).toBe(true);

    expect(await screen.findByRole("dialog", { name: "Agents and models" })).toBeInTheDocument();
  });

  it("reload_should_refresh_the_catalog_and_keep_the_old_list_on_failure", async () => {
    const fetcher = connectFakeHost({ "POST /api/agent-catalog/models/refresh": { status: 500, body: { title: "Failed" } } });
    render(<Harness initial={claudeDefault} />);
    const menu = await openPicker();

    await userEvent.click(within(menu).getByRole("menuitem", { name: "Reload models" }));

    await waitFor(() => expect(fetcher.mock.calls.some(([url, init]) => String(url).endsWith("/api/agent-catalog/models/refresh") && init?.method === "POST")).toBe(true));
    await waitFor(() => expect(agentModelsStore.get().refreshing).toBe(false));
    expect(agentModelsStore.get().agents).toEqual(agentModels());
    expect(screen.getByRole("dialog", { name: "Agents and models" })).toBeInTheDocument();
    expect(within(await openAgent("Claude")).getByRole("menuitemradio", { name: "Sonnet 5.5" })).toBeInTheDocument();
  });

  it("locked_agent_should_list_every_agent_but_only_open_its_own", async () => {
    rememberModelChoice({ agentId: "codex", model: "gpt-6-luna", effort: null });
    const onChange = vi.fn();
    render(
      <AgentModelPicker value={{ agentId: "claude-code", model: null, effort: null }} lockedAgentId="claude-code" currentModelName="Opus 5.5" onChange={onChange} />
    );
    const menu = await openPicker();

    expect(within(menu).getByRole("menuitem", { name: "Codex" })).toHaveAttribute("aria-disabled", "true");
    expect(within(menu).getByRole("menuitem", { name: "Claude" })).not.toHaveAttribute("aria-disabled");
    expect(within(menu).getByRole("menuitemradio", { name: /^Default/ })).toHaveTextContent("DefaultClaude");
    expect(within(menu).getByText("Opus 5.5")).toBeInTheDocument();
    expect(within(await openAgent("Claude")).getAllByRole("menuitemradio")).toHaveLength(3);
  });

  it("level_at_should_snap_the_pointer_to_the_nearest_level", () => {
    expect(levelAt(0, 0, 90, 4)).toBe(0);
    expect(levelAt(40, 0, 90, 4)).toBe(1);
    expect(levelAt(80, 0, 90, 4)).toBe(3);
    expect(levelAt(500, 0, 90, 4)).toBe(3);
    expect(levelAt(-20, 0, 90, 4)).toBe(0);
    expect(levelAt(10, 0, 0, 4)).toBeNull();
  });

  it("picker_agents_should_list_no_models_when_the_catalog_is_missing", () => {
    expect(pickerAgents(["codex"], [], () => "Codex")).toEqual([{ agentId: "codex", label: "Codex", models: [] }]);
  });
});
