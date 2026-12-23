import type { ApiError } from "@/api/apiError";
import type { FieldError } from "@/api/types/common";
import { hasMessage, translate } from "./messages";

const agentUnavailableCode = "Agent.Unavailable";

export function formatProblem(error: Pick<ApiError, "errorCode" | "values" | "message">): string {
  const fallback = translate(error.errorCode, error.values, error.message);
  const reason = error.values?.reason;
  if (error.errorCode === agentUnavailableCode && hasMessage(reason)) {
    return translate(reason, error.values, fallback);
  }

  return fallback;
}

export function formatFieldError(fieldError: FieldError): string {
  return translate(fieldError.code, fieldError.values, fieldError.text);
}
