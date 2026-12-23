import type { ComponentProps } from "react";
import { GitBranchPlus } from "lucide-react";
import { t } from "@/i18n";
import { HeaderAction } from "../HeaderAction";
import { commandKeys } from "../keyboard/shortcutKeys";

type NewLaneButtonProps = Omit<ComponentProps<typeof HeaderAction>, "label" | "icon" | "keys">;

export function NewLaneButton(props: NewLaneButtonProps) {
  return <HeaderAction label={t("command.newLane")} icon={<GitBranchPlus aria-hidden="true" />} keys={commandKeys("new-lane")?.keys} primary {...props} />;
}
