import { useRef, type ReactNode } from "react"
import { SlidingIndicator, useSlidingIndicator } from "@/components/motion"
import { cn } from "@/lib/utils"

interface UnderlineTab<T extends string> {
  value: T
  label: ReactNode
}

interface UnderlineTabsProps<T extends string> {
  label: string
  items: UnderlineTab<T>[]
  value: T
  onChange: (value: T) => void
  className?: string
  inline?: boolean
}

function UnderlineTabs<T extends string>({ label, items, value, onChange, className, inline = false }: UnderlineTabsProps<T>) {
  const list = useRef<HTMLDivElement>(null)
  const indicator = useSlidingIndicator(list, {
    activeSelector: '[role="tab"][aria-selected="true"]',
    selectionAttribute: "aria-selected"
  })

  const focusTab = (index: number) => {
    const next = items[(index + items.length) % items.length]
    onChange(next.value)
    list.current?.querySelectorAll<HTMLElement>('[role="tab"]')[(index + items.length) % items.length]?.focus()
  }

  return (
    <div
      ref={list}
      role="tablist"
      aria-label={label}
      data-slot="underline-tabs"
      className={cn("relative flex flex-none gap-1", inline ? "items-stretch" : "border-b border-divider px-6 max-[720px]:px-3.5", className)}
    >
      {items.map((item, index) => {
        const selected = item.value === value
        return (
          <button
            key={item.value}
            type="button"
            role="tab"
            aria-selected={selected}
            tabIndex={selected ? 0 : -1}
            onClick={() => onChange(item.value)}
            onKeyDown={(event) => {
              if (event.key === "ArrowRight" || event.key === "ArrowLeft") {
                event.preventDefault()
                focusTab(index + (event.key === "ArrowRight" ? 1 : -1))
              }
            }}
            className={cn(
              "inline-flex items-center gap-1.5 rounded-sm px-2.5 text-[13px] outline-none focus-ring-inset",
              inline ? "py-0" : "pt-2.5 pb-2",
              selected ? "text-text" : "text-muted-foreground hover:text-text"
            )}
          >
            {item.label}
          </button>
        )
      })}
      <SlidingIndicator state={indicator} variant="underline" />
    </div>
  )
}

export { UnderlineTabs }
export type { UnderlineTab }
