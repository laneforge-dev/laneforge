import { ApiError } from "../../api/apiError";
import { formatFieldError, formatProblem, t } from "@/i18n";

export function fieldMessage(error: ApiError, field: string): string | null {
  const wanted = field.toLowerCase();
  const listed = error.fields.find((candidate) => candidate.field.toLowerCase() === wanted);
  return listed ? formatFieldError(listed) : error.fieldError(field);
}

export function problemMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    return formatProblem(error);
  }

  return error instanceof Error ? t("settings.error.generic") : fallback;
}
