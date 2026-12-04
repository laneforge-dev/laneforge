import * as React from "react"
import { cva, type VariantProps } from "class-variance-authority"
import { cn } from "@/lib/utils"
import { Slot } from "radix-ui"

const buttonVariants = cva(
  "inline-flex shrink-0 cursor-pointer items-center justify-center gap-2 rounded-sm border text-[13px] whitespace-nowrap outline-none transition-[background-color,color,box-shadow] hover:shadow-[inset_0_0_0_100vmax_color-mix(in_srgb,var(--text)_7%,transparent)] active:translate-y-px focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:pointer-events-none disabled:opacity-50 aria-invalid:border-destructive [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4",
  {
    variants: {
      variant: {
        default: "border-brand bg-brand font-bold text-on-brand",
        destructive: "border-warn bg-warn text-on-warn",
        outline: "border-line-strong bg-surface text-text",
        secondary: "border-line bg-raised text-text",
        ghost: "border-transparent bg-transparent text-muted-foreground hover:text-text",
        quietDanger: "border-line-strong bg-surface text-warn",
        link: "border-transparent text-brand-ink underline-offset-4 hover:underline hover:shadow-none",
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
  ...props
}: React.ComponentProps<"button"> &
  VariantProps<typeof buttonVariants> & {
    asChild?: boolean
  }) {
  const Comp = asChild ? Slot.Root : "button"

  return (
    <Comp
      data-slot="button"
      data-variant={variant}
      data-size={size}
      className={cn(buttonVariants({ variant, size, className }))}
      {...props}
    />
  )
}

export { Button, buttonVariants }
