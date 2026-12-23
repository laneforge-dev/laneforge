import type { ReactNode } from "react";
import { FieldProvider } from "@/components/ui/field-context";
import { useFormFieldError } from "./Form";

interface FieldProps {
  id: string;
  label: string;
  name?: string;
  hint?: ReactNode;
  error?: string | null;
  children: ReactNode;
}

export function Field({ id, label, name, hint, error, children }: FieldProps) {
  const formError = useFormFieldError(name);
  const message = error || formError;
  const describedBy = message ? `${id}-error` : hint ? `${id}-hint` : undefined;

  return (
    <FieldProvider value={{ id, "aria-invalid": message ? true : undefined, "aria-describedby": describedBy }}>
      <div className="grid content-start gap-1.5 text-xs text-muted-foreground">
        <label htmlFor={id}>{label}</label>
        {children}
        {message ? (
          <p id={`${id}-error`} role="alert" className="text-[11px] leading-[1.35] text-destructive">
            {message}
          </p>
        ) : (
          hint && (
            <p id={`${id}-hint`} className="text-[11px] leading-[1.35]">
              {hint}
            </p>
          )
        )}
      </div>
    </FieldProvider>
  );
}
