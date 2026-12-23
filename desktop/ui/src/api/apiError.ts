import type { FieldError } from "./types/common";

export class ApiError extends Error {
  readonly status: number;
  readonly errorCode: string | null;
  readonly title: string;
  readonly fieldErrors: Record<string, string[]>;
  readonly fields: FieldError[];
  readonly values: Record<string, string>;
  readonly body: Record<string, unknown>;

  constructor(
    status: number,
    title: string,
    detail: string,
    errorCode: string | null,
    fieldErrors: Record<string, string[]>,
    fields: FieldError[] = [],
    values: Record<string, string> = {},
    body: Record<string, unknown> = {}
  ) {
    super(detail || title);
    this.name = "ApiError";
    this.status = status;
    this.title = title;
    this.errorCode = errorCode;
    this.fieldErrors = fieldErrors;
    this.fields = fields;
    this.values = values;
    this.body = body;
  }

  fieldError(field: string): string | null {
    const wanted = field.toLowerCase();
    const listed = this.fields.find((candidate) => candidate.field.toLowerCase() === wanted);
    if (listed) {
      return listed.text;
    }

    const match = Object.entries(this.fieldErrors).find(([key]) => key.toLowerCase() === wanted);
    return match?.[1][0] ?? null;
  }

  static async fromResponse(response: Response): Promise<ApiError> {
    let body: Record<string, unknown> = {};
    try {
      body = (await response.json()) as Record<string, unknown>;
    } catch {
      body = {};
    }

    return new ApiError(
      response.status,
      typeof body.title === "string" ? body.title : `Request failed (${response.status})`,
      typeof body.detail === "string" ? body.detail : "",
      typeof body.errorCode === "string" ? body.errorCode : null,
      isFieldErrors(body.errors) ? body.errors : {},
      Array.isArray(body.fieldErrors) ? (body.fieldErrors as FieldError[]) : [],
      isTextMap(body.values) ? body.values : {},
      body
    );
  }
}

function isFieldErrors(value: unknown): value is Record<string, string[]> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function isTextMap(value: unknown): value is Record<string, string> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}
