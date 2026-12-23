import type { DisplayText as DisplayTextValue } from "@/api/types/common";
import { translate } from "./messages";

export function displayTextToString(value: DisplayTextValue): string {
  return translate(value.code, value.values, value.text);
}

export function DisplayText({ value }: { value: DisplayTextValue }) {
  return <>{displayTextToString(value)}</>;
}
