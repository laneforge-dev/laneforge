import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ApiError } from "@/api/apiError";
import { Input } from "@/components/ui/input";
import { Field } from "./Field";
import { Form } from "./Form";

function failure(init: { fields?: ApiError["fields"]; fieldErrors?: Record<string, string[]>; errorCode?: string | null; detail?: string }): ApiError {
  return new ApiError(400, "Bad request", init.detail ?? "Server detail", init.errorCode ?? null, init.fieldErrors ?? {}, init.fields ?? []);
}

function Example({ error }: { error: ApiError | null }) {
  return (
    <Form error={error} aria-label="Lane">
      <Field id="lane-name" name="name" label="Lane name">
        <Input />
      </Field>
      <Field id="lane-branch" name="baseBranch" label="Base branch">
        <Input />
      </Field>
    </Form>
  );
}

describe("Form", () => {
  it("shows_a_field_error_at_its_field_translated", () => {
    render(
      <Example
        error={failure({
          fields: [{ field: "Name", code: "Validation.PeriodTooLong", text: "fallback text", values: { maximum: "31" } }]
        })}
      />
    );

    const input = screen.getByLabelText("Lane name");
    expect(input).toHaveAttribute("aria-invalid", "true");
    expect(input).toHaveAccessibleDescription(/31/);
    expect(screen.getByRole("alert")).toHaveTextContent(/31/);
    expect(screen.queryByText("fallback text")).not.toBeInTheDocument();
    expect(screen.getByLabelText("Base branch")).not.toHaveAttribute("aria-invalid");
  });

  it("falls_back_to_the_field_text_for_an_unknown_code", () => {
    render(<Example error={failure({ fields: [{ field: "baseBranch", code: "Unknown.Code", text: "Branch is missing.", values: {} }] })} />);

    expect(screen.getByLabelText("Base branch")).toHaveAccessibleDescription("Branch is missing.");
  });

  it("uses_the_validation_map_when_no_field_list_is_sent", () => {
    render(<Example error={failure({ fieldErrors: { Name: ["Name is required."] } })} />);

    expect(screen.getByLabelText("Lane name")).toHaveAccessibleDescription("Name is required.");
  });

  it("shows_a_problem_without_fields_as_one_alert", () => {
    render(<Example error={failure({ detail: "The host is busy." })} />);

    expect(screen.getByRole("alert")).toHaveTextContent("The host is busy.");
    expect(screen.getByLabelText("Lane name")).not.toHaveAttribute("aria-invalid");
  });

  it("shows_nothing_without_an_error", () => {
    render(<Example error={null} />);

    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });
});
