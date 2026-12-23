import { Children, Fragment, type ReactNode } from "react";
import { Hint } from "@/components/Hint";
import { Button } from "@/components/ui/button";
import { DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { FieldProvider } from "@/components/ui/field-context";
import { t } from "@/i18n";
import { ariaKeyShortcuts, keyParts } from "@/lib/keys";
import { cn } from "@/lib/utils";

interface CreateDialogHeaderProps {
  title: string;
  description?: string;
  children?: ReactNode;
}

export function CreateDialogHeader({ title, description, children }: CreateDialogHeaderProps) {
  const pickers = Children.toArray(children);
  return (
    <DialogHeader className="min-w-0 pr-8">
      <div className="flex min-w-0 flex-wrap items-center gap-1.5">
        {pickers.map((picker, index) => (
          <Fragment key={index}>
            {picker}
            <span aria-hidden="true" className="text-faint">
              ›
            </span>
          </Fragment>
        ))}
        <DialogTitle className="text-[13px] font-normal tracking-normal text-muted-foreground">{title}</DialogTitle>
      </div>
      {description && <DialogDescription className="sr-only">{description}</DialogDescription>}
    </DialogHeader>
  );
}

interface PropertyRowProps {
  testId?: string;
  className?: string;
  children: ReactNode;
}

export function PropertyRow({ testId, className, children }: PropertyRowProps) {
  return (
    <div data-testid={testId} className={cn("flex min-w-0 flex-wrap items-center gap-1.5", className)}>
      {children}
    </div>
  );
}

interface FormNotesProps {
  id?: string;
  children: ReactNode;
}

export function FormNotes({ id, children }: FormNotesProps) {
  if (Children.toArray(children).length === 0) {
    return null;
  }

  return (
    <div id={id} className="-mt-1 grid min-w-0 gap-1 text-[11.5px] leading-[1.35]">
      {children}
    </div>
  );
}

interface FormErrorProps {
  id?: string;
  children: ReactNode;
}

export function FormError({ id, children }: FormErrorProps) {
  return (
    <p id={id} role="alert" className="m-0 text-destructive">
      {children}
    </p>
  );
}

interface CreateDialogFieldProps {
  id: string;
  error?: string | null;
  note?: ReactNode;
  children: ReactNode;
}

export function CreateDialogField({ id, error, note, children }: CreateDialogFieldProps) {
  const errorId = `${id}-error`;
  const noteId = `${id}-note`;
  const describedBy = error ? errorId : note ? noteId : undefined;
  return (
    <FieldProvider value={{ id, "aria-invalid": error ? true : undefined, "aria-describedby": describedBy }}>
      <div className="grid min-w-0 gap-1">
        {children}
        {error ? (
          <p id={errorId} role="alert" className="m-0 text-[11.5px] leading-[1.35] text-destructive">
            {error}
          </p>
        ) : (
          note && (
            <div id={noteId} className="text-[11.5px] leading-[1.35] text-muted-foreground">
              {note}
            </div>
          )
        )}
      </div>
    </FieldProvider>
  );
}

interface CreateDialogFooterProps {
  submitLabel: string;
  busy: boolean;
  loadingLabel?: string;
  disabled?: boolean;
  onCancel: () => void;
}

const submitKeys = { key: "↵", mod: true };

export function CreateDialogFooter({ submitLabel, busy, loadingLabel, disabled, onCancel }: CreateDialogFooterProps) {
  const keys = keyParts(submitKeys);
  return (
    <DialogFooter className="flex-row items-center max-[780px]:flex-row max-[780px]:items-center">
      <Button type="button" variant="ghost" onClick={onCancel} disabled={busy}>
        {t("common.cancel")}
      </Button>
      <Hint label={busy ? loadingLabel : undefined} keys={busy && loadingLabel ? undefined : keys}>
        <Button type="submit" variant="default" loading={busy} disabled={disabled} aria-keyshortcuts={ariaKeyShortcuts(keys)}>
          {submitLabel}
        </Button>
      </Hint>
    </DialogFooter>
  );
}
