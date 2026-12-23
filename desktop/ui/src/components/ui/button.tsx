import * as React from "react"
import { cva, type VariantProps } from "class-variance-authority"
import { cn } from "@/lib/utils"
import { Loader2 } from "lucide-react"
import { Slot } from "radix-ui"
import { Tooltip, TooltipContent, TooltipTrigger } from "./tooltip"

const buttonVariants = cva(
  "inline-flex shrink-0 cursor-pointer items-center justify-center gap-2 rounded-md border text-[13px] whitespace-nowrap outline-none transition-[background-color,color,box-shadow,scale] hover:shadow-[inset_0_0_0_100vmax_color-mix(in_srgb,var(--text)_7%,transparent)] active:scale-[0.97] focus-ring disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4",
  {
    variants: {
      variant: {
        default: "border-transparent bg-text font-medium text-bg hover:bg-text/85 hover:shadow-none disabled:bg-raised/50 disabled:text-faint disabled:opacity-100",
        selected: "border-transparent bg-raised text-text",
        destructive: "border-warn bg-warn text-on-warn",
        outline: "border-divider bg-transparent text-text",
        secondary: "border-transparent bg-raised text-text",
        ghost: "border-transparent bg-transparent text-muted-foreground hover:text-text",
        quietDanger: "border-divider bg-transparent text-text",
        link: "border-transparent text-text underline underline-offset-4 hover:underline hover:shadow-none",
      },
      size: {
        default: "min-h-9 px-3",
        xs: "min-h-6 gap-1 px-2 text-xs [&_svg:not([class*='size-'])]:size-3",
        sm: "min-h-[30px] gap-1.5 px-2 text-xs",
        lg: "min-h-10 px-5",
        icon: "size-9 p-0",
        "icon-xs": "size-6 p-0 [&_svg:not([class*='size-'])]:size-3",
        "icon-sm": "size-[30px] p-0",
        "icon-lg": "size-10 p-0",
      },
    },
    defaultVariants: {
      variant: "outline",
      size: "default",
    },
  }
)

function Button({
  className,
  variant = "outline",
  size = "default",
  asChild = false,
  loading = false,
  loadingLabel,
  children,
  onClick,
  type,
  ...props
}: React.ComponentProps<"button"> &
  VariantProps<typeof buttonVariants> & {
    asChild?: boolean
    loading?: boolean
    loadingLabel?: string
  }) {
  const Comp = asChild ? Slot.Root : "button"
  const busy = loading && !asChild

  const handleClick = (event: React.MouseEvent<HTMLButtonElement>) => {
    if (busy) {
      event.preventDefault()
      return
    }
    onClick?.(event)
  }

  const button = (
    <Comp
      data-slot="button"
      type={asChild ? type : (type ?? "button")}
      data-variant={variant}
      data-size={size}
      className={cn(buttonVariants({ variant, size, className }), busy && "relative cursor-progress")}
      aria-busy={busy || undefined}
      aria-disabled={busy || undefined}
      onClick={handleClick}
      {...props}
    >
      {busy ? (
        <>
          <span className="inline-flex items-center gap-[inherit] opacity-0">{children}</span>
          <Loader2 aria-hidden="true" className="absolute animate-spin" />
        </>
      ) : (
        children
      )}
    </Comp>
  )

  if (!loadingLabel) {
    return button
  }

  return (
    <Tooltip>
      <TooltipTrigger asChild>{button}</TooltipTrigger>
      {busy && <TooltipContent>{loadingLabel}</TooltipContent>}
    </Tooltip>
  )
}

export { Button, buttonVariants }
