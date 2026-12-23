import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { TooltipProvider } from "@/components/ui/tooltip";
import type { Repository, RepositoryTaskPrefix } from "../../api/types/repositories";
import { useStore } from "../../state/createStore";
import { repositoriesStore } from "../../state/stores";
import { connectFakeHost, type FakeRoutes } from "../../test/fakeHost";
import { repository } from "../../test/fixtures";
import { RepositorySettingsTab } from "./RepositorySettingsTab";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const listRoute = "GET /api/repos/repo-1/task-prefixes";

function usage(prefix: string, isDefault: boolean, taskCount: number, firstNumber: number | null = null, lastNumber: number | null = null): RepositoryTaskPrefix {
  return { prefix, isDefault, taskCount, firstNumber, lastNumber };
}

function Tab() {
  const current = useStore(repositoriesStore).find((candidate) => candidate.id === "repo-1");
  return current ? <RepositorySettingsTab repository={current} /> : null;
}

function setup(seeded: Repository, routes: FakeRoutes) {
  repositoriesStore.set([seeded]);
  const fetcher = connectFakeHost(routes);
  render(
    <TooltipProvider>
      <Tab />
    </TooltipProvider>
  );
  return fetcher;
}

function prefixSection() {
  return within(screen.getByRole("region", { name: "Task prefixes" }));
}

const three = repository({ name: "web", taskPrefix: "WEB", taskPrefixes: ["WEB", "UI", "OPS"] });
const threeUsage = [usage("WEB", true, 12, 1, 12), usage("UI", false, 3, 1, 3), usage("OPS", false, 0)];

describe("RepositorySettingsTab", () => {
  beforeEach(() => {
    toast.success.mockClear();
    toast.error.mockClear();
  });

  it("lists_each_prefix_with_its_task_count_and_the_default", async () => {
    setup(three, { [listRoute]: { body: threeUsage } });

    expect(await prefixSection().findByText("12 tasks")).toBeInTheDocument();
    expect(prefixSection().getByText("Default")).toBeInTheDocument();
    expect(prefixSection().getByText("0 tasks")).toBeInTheDocument();
    expect(prefixSection().getAllByRole("button", { name: /^Make default: / }).map((button) => button.getAttribute("aria-label"))).toEqual(["Make default: UI", "Make default: OPS"]);
    expect(prefixSection().getByRole("button", { name: "Remove prefix UI" })).toBeInTheDocument();
  });

  it("names_everything_removal_deletes_and_styles_the_button_as_destructive", () => {
    setup(three, { [listRoute]: { body: threeUsage } });

    const danger = within(screen.getByRole("region", { name: "Danger zone" }));
    expect(danger.getByText(/deletes its lanes, the sessions it ran here, its tasks, and its task prefixes\./)).toBeInTheDocument();
    expect(danger.getByRole("button", { name: "Remove" })).toHaveAttribute("data-variant", "destructive");
  });

  it("adds_a_prefix_with_enter_and_returns_focus_to_add", async () => {
    let sent: unknown = null;
    setup(repository({ taskPrefix: "WEB", taskPrefixes: ["WEB"] }), {
      [listRoute]: { body: [usage("WEB", true, 0)] },
      "POST /api/repos/repo-1/task-prefixes": (init) => {
        sent = JSON.parse(String(init?.body));
        return { body: repository({ taskPrefix: "WEB", taskPrefixes: ["WEB", "UI"] }) };
      }
    });

    await userEvent.click(screen.getByRole("button", { name: "Add prefix" }));
    const input = screen.getByRole("textbox", { name: "New task prefix" });
    expect(input).toHaveFocus();
    await userEvent.type(input, "u{Enter}");
    expect(screen.getByRole("alert")).toHaveTextContent("Use 2 to 6 uppercase letters or digits.");
    await userEvent.type(input, "i{Enter}");

    await waitFor(() => expect(sent).toEqual({ prefix: "UI" }));
    await waitFor(() => expect(screen.queryByRole("textbox", { name: "New task prefix" })).not.toBeInTheDocument());
    await waitFor(() => expect(screen.getByRole("button", { name: "Add prefix" })).toHaveFocus());
    expect(prefixSection().getByText("UI")).toBeInTheDocument();
  });

  it("rejects_a_duplicate_and_cancels_with_escape", async () => {
    const fetcher = setup(repository({ taskPrefix: "WEB", taskPrefixes: ["WEB"] }), { [listRoute]: { body: [usage("WEB", true, 0)] } });

    await userEvent.click(screen.getByRole("button", { name: "Add prefix" }));
    await userEvent.type(screen.getByRole("textbox", { name: "New task prefix" }), "web{Enter}");
    expect(screen.getByRole("alert")).toHaveTextContent("WEB is already a prefix of this repository.");
    await userEvent.keyboard("{Escape}");

    expect(screen.queryByRole("textbox", { name: "New task prefix" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Add prefix" })).toHaveFocus();
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("hides_the_heading_add_while_adding_and_cancels_with_the_x", async () => {
    const fetcher = setup(repository({ taskPrefix: "WEB", taskPrefixes: ["WEB"] }), { [listRoute]: { body: [usage("WEB", true, 0)] } });

    await userEvent.click(prefixSection().getByRole("button", { name: "Add prefix" }));

    const form = screen.getByRole("textbox", { name: "New task prefix" }).closest("form")!;
    expect(prefixSection().getAllByRole("button", { name: "Add prefix" })).toHaveLength(1);
    expect(within(form).getAllByRole("button").map((button) => button.getAttribute("aria-label"))).toEqual(["Cancel", "Add prefix"]);
    expect(within(form).getByRole("button", { name: "Add prefix" })).toBeDisabled();
    await userEvent.click(within(form).getByRole("button", { name: "Cancel" }));

    expect(screen.queryByRole("textbox", { name: "New task prefix" })).not.toBeInTheDocument();
    await waitFor(() => expect(prefixSection().getByRole("button", { name: "Add prefix" })).toHaveFocus());
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
  });

  it("adds_with_the_plus_button_and_disables_the_row_while_the_request_runs", async () => {
    let answer: (() => void) | null = null;
    const fetcher = setup(repository({ taskPrefix: "WEB", taskPrefixes: ["WEB"] }), { [listRoute]: { body: [usage("WEB", true, 0)] } });
    await prefixSection().findByText("0 tasks");
    fetcher.mockImplementationOnce(
      () =>
        new Promise<Response>((resolve) => {
          answer = () => resolve(new Response(JSON.stringify(repository({ taskPrefix: "WEB", taskPrefixes: ["WEB", "UI"] })), { status: 200, headers: { "Content-Type": "application/json" } }));
        })
    );

    await userEvent.click(prefixSection().getByRole("button", { name: "Add prefix" }));
    const form = screen.getByRole("textbox", { name: "New task prefix" }).closest("form")!;
    await userEvent.type(within(form).getByRole("textbox"), "ui");
    await userEvent.click(within(form).getByRole("button", { name: "Add prefix" }));

    await waitFor(() => expect(within(form).getByRole("button", { name: "Add prefix" })).toHaveAttribute("aria-busy", "true"));
    expect(within(form).getByRole("button", { name: "Cancel" })).toBeDisabled();
    await userEvent.keyboard("{Escape}");
    expect(within(form).getByRole("textbox")).toBeInTheDocument();
    answer!();

    await waitFor(() => expect(screen.queryByRole("textbox", { name: "New task prefix" })).not.toBeInTheDocument());
    await waitFor(() => expect(prefixSection().getByRole("button", { name: "Add prefix" })).toHaveFocus());
  });

  it("shows_the_field_error_from_the_host", async () => {
    setup(repository({ taskPrefix: null, taskPrefixes: [] }), {
      [listRoute]: { body: [] },
      "POST /api/repos/repo-1/task-prefixes": {
        status: 400,
        body: { title: "Validation failed", errors: { Prefix: ["Task prefixes use 2 to 6 uppercase letters or digits."] }, fieldErrors: [{ field: "Prefix", code: "Validation.TaskPrefixInvalid", text: "Task prefixes use 2 to 6 uppercase letters or digits." }] }
      }
    });

    expect(screen.getByText("No prefixes yet. Add one to number tasks, for example API-1.")).toBeInTheDocument();
    await userEvent.click(screen.getByRole("button", { name: "Add prefix" }));
    await userEvent.type(screen.getByRole("textbox", { name: "New task prefix" }), "ab{Enter}");

    expect(await screen.findByRole("alert")).toHaveTextContent("Task prefixes use 2 to 6 uppercase letters or digits.");
  });

  it("makes_a_prefix_the_default_and_focuses_its_remove_button", async () => {
    setup(three, {
      [listRoute]: { body: threeUsage },
      "PUT /api/repos/repo-1/task-prefixes/default": { body: { ...three, taskPrefix: "UI" } }
    });

    await userEvent.click(await prefixSection().findByRole("button", { name: "Make default: UI" }));

    await waitFor(() => expect(repositoriesStore.get()[0].taskPrefix).toBe("UI"));
    await waitFor(() => expect(prefixSection().getByRole("button", { name: "Remove prefix UI" })).toHaveFocus());
    expect(prefixSection().getByRole("button", { name: "Make default: WEB" })).toBeInTheDocument();
  });

  it("removes_a_prefix_after_the_dialog_explains_where_its_tasks_go", async () => {
    let removed = false;
    setup(three, {
      [listRoute]: { body: threeUsage },
      "DELETE /api/repos/repo-1/task-prefixes/UI": () => {
        removed = true;
        return { body: { ...three, taskPrefixes: ["WEB", "OPS"] } };
      }
    });

    await prefixSection().findByText("3 tasks");
    await userEvent.click(prefixSection().getByRole("button", { name: "Remove prefix UI" }));
    const dialog = screen.getByRole("alertdialog", { name: "Remove prefix UI?" });
    expect(dialog).toHaveTextContent("3 tasks use it (UI-1 to UI-3). They move to WEB and get new keys. Branches and prompts that already use UI-… keep it.");
    await userEvent.click(within(dialog).getByRole("button", { name: "Remove prefix" }));

    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(removed).toBe(true);
    expect(prefixSection().queryByRole("button", { name: "Remove prefix UI" })).not.toBeInTheDocument();
    await waitFor(() => expect(prefixSection().getByRole("button", { name: "Remove prefix OPS" })).toHaveFocus());
  });

  it("says_a_prefix_without_tasks_is_just_removed_and_cancel_keeps_it", async () => {
    setup(three, { [listRoute]: { body: threeUsage } });

    await prefixSection().findByText("0 tasks");
    await userEvent.click(prefixSection().getByRole("button", { name: "Remove prefix OPS" }));
    const dialog = screen.getByRole("alertdialog", { name: "Remove prefix OPS?" });
    expect(dialog).toHaveTextContent("No tasks use it. The prefix is removed.");
    await userEvent.click(within(dialog).getByRole("button", { name: "Cancel" }));

    await waitFor(() => expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument());
    expect(prefixSection().getByRole("button", { name: "Remove prefix OPS" })).toBeInTheDocument();
  });

  it("blocks_removing_the_default_while_other_prefixes_exist", async () => {
    setup(three, { [listRoute]: { body: threeUsage } });

    await userEvent.click(prefixSection().getByRole("button", { name: "Remove prefix WEB" }));

    expect(screen.queryByRole("alertdialog")).not.toBeInTheDocument();
    expect(toast.error).toHaveBeenCalledWith("WEB is the default prefix. Make another prefix the default first.");
  });

  it("shows_a_toast_when_the_host_rejects_the_removal", async () => {
    setup(three, {
      [listRoute]: { body: threeUsage },
      "DELETE /api/repos/repo-1/task-prefixes/OPS": { status: 404, body: { title: "Task prefix not found", detail: "Missing.", errorCode: "Task.PrefixNotFound", values: { prefix: "OPS" } } }
    });

    await userEvent.click(prefixSection().getByRole("button", { name: "Remove prefix OPS" }));
    await userEvent.click(within(screen.getByRole("alertdialog")).getByRole("button", { name: "Remove prefix" }));

    await waitFor(() => expect(toast.error).toHaveBeenCalledWith("This repository has no task prefix OPS."));
    expect(repositoriesStore.get()[0].taskPrefixes).toEqual(["WEB", "UI", "OPS"]);
  });
});
