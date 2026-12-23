import type { ReactNode } from "react";
import { Info } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { t } from "@/i18n";

interface SettingsInfoProps {
  subject: string;
  children: ReactNode;
}

export function SettingsInfo({ subject, children }: SettingsInfoProps) {
  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <Button
          type="button"
          variant="ghost"
          aria-label={t("settings.info.about", { setting: subject })}
          className="size-4 min-h-4 flex-none cursor-default rounded-full p-0 text-muted-foreground hover:bg-transparent hover:text-text [&_svg]:size-3.5"
        >
          <Info aria-hidden="true" />
        </Button>
      </TooltipTrigger>
      <TooltipContent side="top" className="max-w-[280px]">
        {children}
      </TooltipContent>
    </Tooltip>
  );
}
