import type { ReactNode } from "react";

interface FieldProps {
  id: string;
  label: string;
  hint?: ReactNode;
  error?: string | null;
  children: ReactNode;
}

export function Field({ id, label, hint, error, children }: FieldProps) {
  return (
    <div className="grid content-start gap-2 text-xs text-muted-foreground">
      <label htmlFor={id}>{label}</label>
      {children}
      {error ? (
        <p id={`${id}-error`} role="alert" className="text-warn">
          {error}
        </p>
      ) : (
        hint && <p id={`${id}-hint`}>{hint}</p>
      )}
    </div>
  );
}
