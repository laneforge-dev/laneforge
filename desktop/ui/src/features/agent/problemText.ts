import { formatProblem } from "@/i18n";
import { ApiError } from "../../api/apiError";

export function problemText(error: unknown, fallback: string): string {
  return error instanceof ApiError ? formatProblem(error) : fallback;
}
