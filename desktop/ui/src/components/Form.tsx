import { createContext, useContext, type ComponentProps } from "react";
import type { ApiError } from "@/api/apiError";
import { formatFieldError, formatProblem } from "@/i18n";
import { cn } from "@/lib/utils";

const FormErrorContext = createContext<ApiError | null>(null);

export function fieldErrorText(error: ApiError | null, name: string): string | null {
  if (!error) {
    return null;
  }

  const wanted = name.toLowerCase();
  const listed = error.fields.find((candidate) => candidate.field.toLowerCase() === wanted);
  if (listed) {
    return formatFieldError(listed);
  }

  const entry = Object.entries(error.fieldErrors).find(([key]) => key.toLowerCase() === wanted);
  return entry?.[1][0] ?? null;
}

export function useFormFieldError(name: string | undefined): string | null {
  const error = useContext(FormErrorContext);
  return name ? fieldErrorText(error, name) : null;
}

interface FormProps extends ComponentProps<"form"> {
  error?: ApiError | null;
}

export function Form({ error = null, className, children, ...props }: FormProps) {
  const bound = error !== null && (error.fields.length > 0 || Object.keys(error.fieldErrors).length > 0);

  return (
    <FormErrorContext.Provider value={error}>
      <form data-slot="form" noValidate className={cn("grid gap-4", className)} {...props}>
        {children}
        {error && !bound && (
          <p role="alert" className="text-xs text-destructive">
            {formatProblem(error)}
          </p>
        )}
      </form>
    </FormErrorContext.Provider>
  );
}
