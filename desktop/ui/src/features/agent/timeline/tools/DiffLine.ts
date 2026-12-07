export interface DiffLine {
  kind: "add" | "remove" | "context" | "gap";
  text: string;
  oldNumber: number | null;
  newNumber: number | null;
}
