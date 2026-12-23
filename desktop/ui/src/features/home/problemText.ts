import { ApiError } from "../../api/apiError";
import { formatProblem, t, type MessageKey } from "@/i18n";

export function problemText(error: unknown, fallback: MessageKey): string {
  return error instanceof ApiError ? formatProblem(error) : t(fallback);
}
