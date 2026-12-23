import type { ExternalToast, toast as sonnerToast } from "sonner"

type ToastApi = typeof sonnerToast
type ToastKind = "success" | "error" | "warning" | "info" | "message"
type Show = (message: Parameters<ToastApi["success"]>[0], data?: ExternalToast) => string | number

const kinds: ToastKind[] = ["success", "error", "warning", "info", "message"]
const patched = new WeakSet<ToastApi>()

export function dedupeIdenticalToasts(api: ToastApi): void {
  if (patched.has(api)) {
    return
  }

  patched.add(api)
  for (const kind of kinds) {
    const show: Show = api[kind]
    const deduped: Show = (message, data) =>
      show(message, typeof message === "string" && data?.id === undefined ? { ...data, id: [data?.toasterId, kind, message].filter(Boolean).join(":") } : data)
    api[kind] = deduped
  }
}
