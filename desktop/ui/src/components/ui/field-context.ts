import { createContext, useContext } from "react";

interface FieldControlProps {
  id?: string;
  "aria-invalid"?: boolean | "true" | "false" | "grammar" | "spelling";
  "aria-describedby"?: string;
}

const FieldContext = createContext<FieldControlProps>({});

const FieldProvider = FieldContext.Provider;

function useFieldControl(props: FieldControlProps): FieldControlProps {
  const field = useContext(FieldContext);
  return {
    id: props.id ?? field.id,
    "aria-invalid": props["aria-invalid"] ?? field["aria-invalid"],
    "aria-describedby": props["aria-describedby"] ?? field["aria-describedby"]
  };
}

export { FieldProvider, useFieldControl };
export type { FieldControlProps };
