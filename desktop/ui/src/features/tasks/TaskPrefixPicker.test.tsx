import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { Repository } from "../../api/types/repositories";
import { initialTasksState, tasksStore } from "../../domain/tasks/taskStore";
import { useStore } from "../../state/createStore";
import { repositoriesStore } from "../../state/stores";
import { connectFakeHost, type FakeRoutes } from "../../test/fakeHost";
import { repository } from "../../test/fixtures";
import { TaskPrefixPicker } from "./TaskPrefixPicker";

const toast = vi.hoisted(() => ({ success: vi.fn(), error: vi.fn() }));
vi.mock("sonner", () => ({ toast }));

const route = "POST /api/repos/repo-1/task-prefixes";

function Picker() {
  const current = useStore(repositoriesStore).find((candidate) => candidate.id === "repo-1");
  return current ? <TaskPrefixPicker repository={current} /> : null;
}

function setup(seeded: Repository, routes: FakeRoutes) {
  repositoriesStore.set([seeded]);
  tasksStore.set({ ...initialTasksState, loaded: false });
  const fetcher = connectFakeHost(routes);
  render(<Picker />);
  return fetcher;
}

function sentBody(fetcher: ReturnType<typeof connectFakeHost>): unknown {
  const call = fetcher.mock.calls.find(([, init]) => init?.method === "POST");
  return JSON.parse(String(call?.[1]?.body));
}

async function openPicker() {
  await userEvent.click(screen.getByRole("button", { name: /^Task prefix:/ }));
  return screen.getByRole("textbox", { name: "Task prefix" });
}

function hint(): HTMLElement {
  const describedBy = screen.getByRole("textbox", { name: "Task prefix" }).getAttribute("aria-describedby") ?? "";
  const element = document.getElementById(describedBy);
  if (!element) {
    throw new Error("The prefix hint is missing");
  }
  return element;
}

describe("TaskPrefixPicker", () => {
  beforeEach(() => {
    toast.success.mockClear();
  });

  it("creates_a_prefix_with_enter_and_closes", async () => {
    const fetcher = setup(repository({ name: "api", taskPrefix: null }), { [route]: { body: repository({ name: "api", taskPrefix: "API", taskPrefixes: ["API"] }) } });
    expect(screen.getByRole("button", { name: /^Task prefix:/ })).toHaveTextContent("No prefix");

    const input = await openPicker();
    await userEvent.clear(input);
    await userEvent.type(input, "api");
    expect(hint()).toHaveTextContent("Use 2 to 6 uppercase letters or digits, for example API-1, API-2…");
    await userEvent.type(input, "{Enter}");

    await waitFor(() => expect(screen.queryByRole("textbox", { name: "Task prefix" })).not.toBeInTheDocument());
    expect(sentBody(fetcher)).toEqual({ prefix: "API" });
    expect(screen.queryByRole("button", { name: /^Task prefix:/ })).not.toBeInTheDocument();
  });

  it("suggests_a_prefix_from_the_repository_name_for_the_user_to_confirm", async () => {
    const fetcher = setup(repository({ name: "api-gateway", taskPrefix: null }), { [route]: { body: repository({ name: "api-gateway", taskPrefix: "AG", taskPrefixes: ["AG"] }) } });

    const input = await openPicker();

    expect(input).toHaveValue("AG");
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);
    await userEvent.click(screen.getByRole("button", { name: "Create prefix" }));
    await waitFor(() => expect(sentBody(fetcher)).toEqual({ prefix: "AG" }));
  });

  it("shows_why_a_prefix_is_invalid_and_blocks_create_without_truncating", async () => {
    const fetcher = setup(repository({ taskPrefix: null }), {});

    const input = await openPicker();
    await userEvent.clear(input);
    await userEvent.type(input, "A");
    expect(hint()).toHaveTextContent("Use 2 to 6 uppercase letters or digits.");
    expect(input).toHaveAttribute("aria-invalid", "true");
    expect(screen.getByRole("button", { name: "Create prefix" })).toBeDisabled();

    await userEvent.clear(input);
    await userEvent.type(input, "TOOLONGX{Enter}");
    expect(input).toHaveValue("TOOLONGX");
    expect(hint()).toHaveTextContent("Use 2 to 6 uppercase letters or digits.");
    expect(screen.getByRole("button", { name: "Create prefix" })).toBeDisabled();
    expect(fetcher.mock.calls.some(([, init]) => init?.method === "POST")).toBe(false);

    await userEvent.clear(input);
    await userEvent.type(input, "ok1");
    expect(hint()).toHaveTextContent("for example OK1-1, OK1-2…");
    expect(input).not.toHaveAttribute("aria-invalid");
  });

  it("keeps_each_example_key_on_one_line", async () => {
    setup(repository({ name: "a1", taskPrefix: null }), {});

    const input = await openPicker();
    await userEvent.clear(input);
    await userEvent.type(input, "a1");

    const keys = Array.from(hint().querySelectorAll(".whitespace-nowrap")).map((element) => element.textContent);
    expect(keys).toEqual(["A1-1", "A1-2"]);
  });

  it("renders_nothing_once_the_repository_has_a_prefix", () => {
    setup(repository({ taskPrefix: "API", taskPrefixes: ["API"] }), {});

    expect(screen.queryByRole("button", { name: /^Task prefix:/ })).not.toBeInTheDocument();
  });

  it("shows_the_problem_when_the_host_rejects_the_prefix", async () => {
    setup(repository({ taskPrefix: null }), {
      [route]: { status: 409, body: { title: "Task prefix taken", detail: "Taken.", errorCode: "Task.PrefixTaken", values: { prefix: "API" } } }
    });

    const input = await openPicker();
    await userEvent.clear(input);
    await userEvent.type(input, "api{Enter}");

    expect(await screen.findByRole("alert")).toHaveTextContent("Another repository already uses API.");
    expect(screen.getByRole("textbox", { name: "Task prefix" })).toBeInTheDocument();
    expect(repositoriesStore.get()[0].taskPrefix).toBeNull();
  });

  it("shows_the_field_error_from_the_host", async () => {
    setup(repository({ taskPrefix: null }), {
      [route]: { status: 400, body: { title: "Validation failed", errors: { Prefix: ["Task prefixes use 2 to 6 uppercase letters or digits."] } } }
    });

    const input = await openPicker();
    await userEvent.clear(input);
    await userEvent.type(input, "ab{Enter}");

    expect(await screen.findByRole("alert")).toHaveTextContent("Task prefixes use 2 to 6 uppercase letters or digits.");
  });
});
