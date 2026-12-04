export class ApiError extends Error {
  readonly status: number;
  readonly errorCode: string | null;
  readonly title: string;
  readonly fieldErrors: Record<string, string[]>;

  constructor(status: number, title: string, detail: string, errorCode: string | null, fieldErrors: Record<string, string[]>) {
    super(detail || title);
    this.name = "ApiError";
    this.status = status;
    this.title = title;
    this.errorCode = errorCode;
    this.fieldErrors = fieldErrors;
  }

  fieldError(field: string): string | null {
    const match = Object.entries(this.fieldErrors).find(([key]) => key.toLowerCase() === field.toLowerCase());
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
      isFieldErrors(body.errors) ? body.errors : {}
    );
  }
}

function isFieldErrors(value: unknown): value is Record<string, string[]> {
  return typeof value === "object" && value !== null;
}
