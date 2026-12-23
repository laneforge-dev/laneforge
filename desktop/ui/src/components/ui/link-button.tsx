import * as React from "react"
import { toast } from "sonner"
import { t } from "@/i18n"
import { openExternal } from "@/lib/openExternal"
import { cn } from "@/lib/utils"
import { Button } from "./button"
import { Tooltip, TooltipContent, TooltipTrigger } from "./tooltip"

type LinkButtonProps = Omit<React.ComponentProps<"a">, "href"> & {
  href: string
  destination?: string
}

function displayAddress(href: string) {
  return href.replace(/^(https?:\/\/|mailto:)/i, "").replace(/\/$/, "")
}

function isExternal(href: string) {
  return /^(https?:\/\/|mailto:)/i.test(href)
}

function LinkButton({ href, destination, className, onClick, children, ...props }: LinkButtonProps) {
  const external = isExternal(href)
  const hint = destination ?? (external ? displayAddress(href) : undefined)

  const handleClick = (event: React.MouseEvent<HTMLAnchorElement>) => {
    onClick?.(event)
    if (event.defaultPrevented || !external) {
      return
    }
    event.preventDefault()
    void openExternal(href).catch(() => toast.error(t("link.openFailed")))
  }

  const anchor = (
    <Button asChild variant="link" size="xs" className={cn("min-h-0 px-0", className)}>
      <a href={href} onClick={handleClick} {...(external ? { rel: "noopener noreferrer" } : {})} {...props}>
        {children}
      </a>
    </Button>
  )

  if (!hint) {
    return anchor
  }

  return (
    <Tooltip>
      <TooltipTrigger asChild>{anchor}</TooltipTrigger>
      <TooltipContent>{hint}</TooltipContent>
    </Tooltip>
  )
}

export { LinkButton }
