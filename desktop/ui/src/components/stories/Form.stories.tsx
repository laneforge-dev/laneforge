import type { Meta, StoryObj } from "@storybook/react-vite";
import { expect, within } from "storybook/test";
import { ApiError } from "@/api/apiError";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Matrix, Specimen, ThemePair } from "@/components/ui/stories/Specimen";
import { Field } from "../Field";
import { Form } from "../Form";

function problem(init: { fields?: ApiError["fields"]; fieldErrors?: Record<string, string[]>; detail?: string; errorCode?: string | null }): ApiError {
  return new ApiError(400, "Bad request", init.detail ?? "The request could not be processed.", init.errorCode ?? null, init.fieldErrors ?? {}, init.fields ?? []);
}

function LaneForm({ error }: { error: ApiError | null }) {
  return (
    <Form error={error} className="w-80">
      <Field id="form-name" name="name" label="Lane name" hint="Used as the branch name.">
        <Input />
      </Field>
      <Field id="form-base" name="baseBranch" label="Base branch">
        <Input defaultValue="main" />
      </Field>
      <div className="flex justify-end">
        <Button type="submit" variant="default">
          Create lane
        </Button>
      </div>
    </Form>
  );
}

const fieldErrors = problem({
  fields: [
    { field: "Name", code: "Validation.PeriodTooLong", text: "The period is too long.", values: { maximum: "31" } },
    { field: "baseBranch", code: "Unknown.Code", text: "The base branch does not exist.", values: {} }
  ]
});

const meta = {
  title: "Building blocks/Components/Form",
  component: Form,
  parameters: {
    docs: {
      description: {
        component:
          "Form wrapper that takes the `ApiError` of a failed request and shows each field error at its `Field` (matched by `name`, case-insensitive). Codes are translated with their values and fall back to the server text; a problem without field errors appears once below the fields."
      }
    }
  },
  render: () => <LaneForm error={null} />
} satisfies Meta<typeof Form>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Playground: Story = {};

export const FieldErrors: Story = {
  render: () => <LaneForm error={fieldErrors} />,
  play: async ({ canvasElement }) => {
    const canvas = within(canvasElement);
    await expect(canvas.getByLabelText("Lane name")).toHaveAttribute("aria-invalid", "true");
    await expect(canvas.getByLabelText("Base branch")).toHaveAccessibleDescription("The base branch does not exist.");
  }
};

export const States: Story = {
  parameters: { layout: "padded" },
  render: () => (
    <Matrix>
      <Specimen label="no error">
        <LaneForm error={null} />
      </Specimen>
      <Specimen label="problem without fields">
        <LaneForm error={problem({ detail: "The host is busy. Try again in a moment." })} />
      </Specimen>
      <Specimen label="validation map only">
        <LaneForm error={problem({ fieldErrors: { Name: ["Name is required."] } })} />
      </Specimen>
    </Matrix>
  )
};

export const Themes: Story = {
  render: () => (
    <ThemePair>
      <LaneForm error={fieldErrors} />
    </ThemePair>
  )
};
