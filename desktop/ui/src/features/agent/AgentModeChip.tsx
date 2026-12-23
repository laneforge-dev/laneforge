import { Bot, Check, ChevronDown, ShieldCheck } from "lucide-react";
import type { AgentMode } from "../../api/types/agents";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import { t } from "@/i18n";
import { useRef, useState } from "react";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { cn } from "@/lib/utils";
import { agentModeHint, agentModeLabel, agentModes } from "../../domain/lanes/modeLabels";

interface AgentModeChipProps {
  agent: string;
  agentId?: string;
  mode: AgentMode | null;
  unknownLabel?: string;
  disabled?: boolean;
  onChange: (mode: AgentMode) => void;
  onReturnFocus?: () => void;
}

export function AgentModeChip({ agent, agentId, mode, unknownLabel = "", disabled = false, onChange, onReturnFocus }: AgentModeChipProps) {
  const label = mode ? agentModeLabel(mode) : unknownLabel;
  const [open, setOpen] = useState(false);
  const picked = useRef(false);
  return (
    <DropdownMenu modal={false} open={open} onOpenChange={setOpen}>
      <Tooltip open={open ? false : undefined}>
        <TooltipTrigger asChild>
          <DropdownMenuTrigger asChild>
            <Button
              type="button"
              size="xs"
              variant="ghost"
              disabled={disabled}
              aria-description={t("agent.mode.title")}
              onMouseDown={(event) => event.preventDefault()}
              className="min-h-[30px] gap-1 px-1.5 text-[11.5px] font-normal text-muted-foreground"
            >
              <ShieldCheck className="size-3.5" aria-hidden="true" />
              <span className="text-text">{label}</span>
              <ChevronDown className="size-3 opacity-70" aria-hidden="true" />
            </Button>
          </DropdownMenuTrigger>
        </TooltipTrigger>
        <TooltipContent>{t("agent.mode.tooltip")}</TooltipContent>
      </Tooltip>
      <DropdownMenuContent
        align="start"
        side="top"
        sideOffset={6}
        className="w-80"
        onCloseAutoFocus={(event) => {
          if (onReturnFocus && picked.current) {
            picked.current = false;
            event.preventDefault();
            onReturnFocus();
          }
        }}
      >
        <DropdownMenuLabel className="text-[11px] font-normal text-muted-foreground">{t("agent.mode.title")}</DropdownMenuLabel>
        <DropdownMenuGroup>
          {agentModes.map((option) => (
            <DropdownMenuItem
              key={option}
              onSelect={() => {
                picked.current = true;
                if (option !== mode) {
                  onChange(option);
                }
              }}
              className="items-start gap-2"
            >
              <Check className={cn("mt-0.5 size-3.5", option !== mode && "invisible")} aria-hidden="true" />
              <span className="grid gap-0.5">
                <span>{agentModeLabel(option)}</span>
                <span className="text-[11px] text-muted-foreground">{agentModeHint(option, agentId)}</span>
              </span>
            </DropdownMenuItem>
          ))}
        </DropdownMenuGroup>
        <DropdownMenuSeparator />
        <div className="flex items-center gap-2 px-2 py-1.5 text-[11.5px] text-muted-foreground">
          <Bot className="size-3.5" aria-hidden="true" />
          <span>{t("agent.mode.runs", { agent })}</span>
        </div>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
