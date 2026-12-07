export interface ToolPayload {
  name: string;
  input: string | null;
  result: string | null;
  resultData: string | null;
  isError: boolean;
}
