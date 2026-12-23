import type { Meta, StoryObj } from "@storybook/react-vite";
import { useState, type FormEvent } from "react";
import { FolderGit2 } from "lucide-react";
import { expect, userEvent, waitFor, within } from "storybook/test";
import { ariaKeyShortcuts, keyParts } from "@/lib/keys";
import { AddChip, Chip, propertyChipClass } from "../Chip";
import { CreateDialogField, CreateDialogFooter, CreateDialogHeader, PropertyRow } from "../CreateDialog";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";

interface DemoProps {
  busy?: boolean;
  initialTitle?: string;
}

function DemoDialog({ busy = false, initialTitle = "" }: DemoProps) {
  const [open, setOpen] = useState(true);
  const [title, setTitle] = useState(initialTitle);
  const [error, setError] = useState<string | null>(null);
  const [created, setCreated] = useState<string | null>(null);

  const submit = (event: FormEvent) => {
    event.preventDefault();
    if (title.trim() === "") {
      setError("Enter a title.");
      return;
    }
    setCreated(title.trim());
    setOpen(false);
  };

  return (
    <div className="grid gap-2 text-[13px]">
      <Button variant="outline" onClick={() => setOpen(true)}>
        Open dialog
      </Button>
      {created && <p className="m-0 text-muted-foreground">Created “{created}”</p>}
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent className="gap-3 sm:max-w-[640px]">
          <CreateDialogHeader title="New task" description="Create a task in api-gateway.">
            <AddChip className={propertyChipClass} icon={<FolderGit2 aria-hidden="true" />}>
              api-gateway
            </AddChip>
          </CreateDialogHeader>
          <form onSubmit={submit} noValidate className="grid min-w-0 gap-3">
            <CreateDialogField id="create-dialog-title" error={error}>
              <Input
                aria-label="Title"
                autoFocus
                value={title}
                placeholder="Task title"
                className="h-10 text-[15px]"
                onChange={(event) => {
                  setTitle(event.target.value);
                  setError(null);
                }}
              />
            </CreateDialogField>
            <PropertyRow testId="create-dialog-properties">
              <Chip code="API" className={propertyChipClass}>
                Prefix
              </Chip>
              <Chip className={propertyChipClass}>To do</Chip>
              <Chip className={propertyChipClass}>High</Chip>
            </PropertyRow>
            <CreateDialogFooter submitLabel="Create task" busy={busy} loadingLabel="Creating task…" onCancel={() => setOpen(false)} />
          </form>
        </DialogContent>
      </Dialog>
    </div>
  );
}

const meta = {
  title: "Building blocks/Components/CreateDialog",
  component: DemoDialog,
  parameters: {
    docs: {
      description: {
        component:
          "Parts shared by the create dialogs (New task, New lane): `CreateDialogHeader` puts pickers before the title as a breadcrumb, `CreateDialogField` wraps the main input and shows its error or note right under it, `PropertyRow` holds property chips, `FormNotes` and `FormError` show form-wide notes and errors under the form, and `CreateDialogFooter` has Cancel and a submit button bound to ⌘↵."
      }
    }
  }
} satisfies Meta<typeof DemoDialog>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {
  play: async ({ canvasElement }) => {
    const page = within(canvasElement.ownerDocument.body);
    const dialog = within(await page.findByRole("dialog", { name: "New task" }));
    await waitFor(() => expect(dialog.getByRole("textbox", { name: "Title" })).toHaveFocus());
    await expect(dialog.getByRole("button", { name: "Create task" })).toHaveAttribute("aria-keyshortcuts", ariaKeyShortcuts(keyParts({ key: "↵", mod: true })));
    await expect(dialog.getByRole("button", { name: "Cancel" })).toBeEnabled();
    await expect(dialog.getByTestId("create-dialog-properties")).toHaveTextContent("To do");
  }
};

export const DefaultLight: Story = { ...Default, globals: { theme: "light" } };

export const ValidationError: Story = {
  play: async ({ canvasElement }) => {
    const page = within(canvasElement.ownerDocument.body);
    const dialog = within(await page.findByRole("dialog", { name: "New task" }));
    await userEvent.click(dialog.getByRole("button", { name: "Create task" }));
    await expect(await dialog.findByRole("alert")).toHaveTextContent("Enter a title.");
    const titleBox = dialog.getByRole("textbox", { name: "Title" });
    await expect(titleBox).toHaveAttribute("aria-invalid", "true");
    await expect(titleBox).toHaveAccessibleDescription("Enter a title.");
    const alertBox = dialog.getByRole("alert").getBoundingClientRect();
    await expect(alertBox.top).toBeLessThan(dialog.getByTestId("create-dialog-properties").getBoundingClientRect().top);
    await userEvent.type(dialog.getByRole("textbox", { name: "Title" }), "Rotate the token signing keys");
    await expect(dialog.queryByRole("alert")).toBeNull();
    await userEvent.click(dialog.getByRole("button", { name: "Create task" }));
    await expect(await within(canvasElement).findByText("Created “Rotate the token signing keys”")).toBeVisible();
  }
};

export const ValidationErrorLight: Story = { ...ValidationError, globals: { theme: "light" } };

export const Busy: Story = {
  args: { busy: true, initialTitle: "Rotate the token signing keys" },
  play: async ({ canvasElement }) => {
    const page = within(canvasElement.ownerDocument.body);
    const dialog = within(await page.findByRole("dialog", { name: "New task" }));
    await expect(dialog.getByRole("button", { name: "Cancel" })).toBeDisabled();
  }
};

export const BusyLight: Story = { ...Busy, globals: { theme: "light" } };
