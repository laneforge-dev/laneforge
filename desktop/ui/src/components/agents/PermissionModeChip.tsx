import { useState } from "react";
import { ChevronDown, ShieldCheck } from "lucide-react";
import { Button } from "@/components/ui/button";
import { DropdownMenu, DropdownMenuContent, DropdownMenuRadioGroup, DropdownMenuRadioItem, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { t } from "@/i18n";
import { cn } from "@/lib/utils";
import type { AgentMode } from "../../api/types/agents";
import { agentModeHint, agentModeLabel, agentModes, isAgentMode } from "../../domain/lanes/modeLabels";

interface PermissionModeChipProps {
  value: AgentMode;
  onChange: (mode: AgentMode) => void;
  agentId?: string | null;
  disabled?: boolean;
  className?: string;
}

export function PermissionModeChip({ value, onChange, agentId, disabled = false, className }: PermissionModeChipProps) {
  const [open, setOpen] = useState(false);
  return (
    <DropdownMenu modal={false} open={open} onOpenChange={setOpen}>
      <Tooltip open={open ? false : undefined}>
        <TooltipTrigger asChild>
          <DropdownMenuTrigger asChild>
            <Button
              type="button"
              size="xs"
              variant={open ? "selected" : "ghost"}
              disabled={disabled}
              aria-label={t("agent.mode.trigger", { mode: agentModeLabel(value) })}
              data-testid="permission-mode-chip"
              className={cn("min-h-[30px] gap-1 px-1.5 text-[11.5px] font-normal text-muted-foreground", className)}
            >
              <ShieldCheck className="size-3.5" aria-hidden="true" />
              <span className="text-text @max-[400px]:sr-only">{agentModeLabel(value)}</span>
              <ChevronDown className="size-3 opacity-70 @max-[400px]:hidden" aria-hidden="true" />
            </Button>
          </DropdownMenuTrigger>
        </TooltipTrigger>
        <TooltipContent className="max-w-[320px]">{agentModeHint(value, agentId)}</TooltipContent>
      </Tooltip>
      <DropdownMenuContent align="start" side="top" className="w-[340px] max-w-[calc(100vw-24px)]" aria-label={t("agent.mode.title")}>
        <DropdownMenuRadioGroup value={value} onValueChange={(next) => isAgentMode(next) && onChange(next)}>
          {agentModes.map((mode) => (
            <DropdownMenuRadioItem key={mode} value={mode} className="items-start">
              <span className="grid min-w-0 gap-0.5">
                <span className="text-text">{agentModeLabel(mode)}</span>
                <span className="text-xs whitespace-normal text-muted-foreground">{agentModeHint(mode, agentId)}</span>
              </span>
            </DropdownMenuRadioItem>
          ))}
        </DropdownMenuRadioGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
