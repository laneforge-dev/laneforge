import { describe, expect, it, vi } from "vitest";
import type { toast as sonnerToast } from "sonner";
import { dedupeIdenticalToasts } from "./toast-dedupe";

function fakeApi() {
  const success = vi.fn((_message: unknown, _data?: unknown) => 1);
  const error = vi.fn((_message: unknown, _data?: unknown) => 2);
  const api = Object.assign(vi.fn(), { success, error, warning: vi.fn(), info: vi.fn(), message: vi.fn() });
  return { api: api as unknown as typeof sonnerToast, success, error };
}

describe("dedupeIdenticalToasts", () => {
  it("gives_identical_toasts_one_id_so_they_replace_each_other", () => {
    const { api, success } = fakeApi();
    dedupeIdenticalToasts(api);

    api.success("WEB-1 restored");
    api.success("WEB-1 restored", { description: "Back in the archive." });

    expect(success.mock.calls.map((call) => (call[1] as { id: string }).id)).toEqual(["success:WEB-1 restored", "success:WEB-1 restored"]);
  });

  it("keeps_an_explicit_id_and_separates_kinds", () => {
    const { api, success, error } = fakeApi();
    dedupeIdenticalToasts(api);
    dedupeIdenticalToasts(api);

    api.success("Saved", { id: "settings-saved" });
    api.error("Saved");

    expect(success).toHaveBeenCalledTimes(1);
    expect(success.mock.calls[0][1]).toEqual({ id: "settings-saved" });
    expect(error.mock.calls[0][1]).toEqual({ id: "error:Saved" });
  });

  it("dedupes_per_toaster", () => {
    const { api, success } = fakeApi();
    dedupeIdenticalToasts(api);

    api.success("Path copied", { toasterId: "light" });
    api.success("Path copied", { toasterId: "dark" });

    expect(success.mock.calls.map((call) => (call[1] as { id: string }).id)).toEqual(["light:success:Path copied", "dark:success:Path copied"]);
  });
});
