export interface DisplayText {
  code: string;
  text: string;
  values: Record<string, string>;
}

export interface FieldError {
  field: string;
  code: string;
  text: string;
  values: Record<string, string>;
}
