import type { TestDetails } from "@playwright/test";
import type { ActionId } from "./actions";

export const coversAnnotation = "covers";

export function covers(...ids: ActionId[]): Pick<TestDetails, "annotation"> {
  return { annotation: ids.map((id) => ({ type: coversAnnotation, description: id })) };
}
