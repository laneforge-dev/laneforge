import * as React from "react"
import { Collapsible as CollapsiblePrimitive } from "radix-ui"
import { cn } from "@/lib/utils"

const collapseClass =
  "[&[hidden]]:hidden data-[state=closed]:overflow-hidden data-[animating]:overflow-hidden data-[state=open]:animate-collapse-open data-[state=closed]:animate-collapse-close"

const animatingAttribute = "data-animating"

function markAnimating(event: React.AnimationEvent<HTMLElement>, animating: boolean) {
  if (event.target === event.currentTarget) {
    event.currentTarget.toggleAttribute(animatingAttribute, animating)
  }
}

interface ContentMounted {
  mounted: boolean
  setMounted: (mounted: boolean) => void
}

const ContentMountedContext = React.createContext<ContentMounted | null>(null)

function CollapseRoot(props: React.ComponentProps<typeof CollapsiblePrimitive.Root>) {
  const [mounted, setMounted] = React.useState(false)
  const value = React.useMemo(() => ({ mounted, setMounted }), [mounted])
  return (
    <ContentMountedContext.Provider value={value}>
      <CollapsiblePrimitive.Root {...props} />
    </ContentMountedContext.Provider>
  )
}

function ContentMountedMarker() {
  const setMounted = React.useContext(ContentMountedContext)?.setMounted
  React.useLayoutEffect(() => {
    setMounted?.(true)
    return () => setMounted?.(false)
  }, [setMounted])
  return null
}

function CollapseTrigger(props: React.ComponentProps<typeof CollapsiblePrimitive.CollapsibleTrigger>) {
  const context = React.useContext(ContentMountedContext)
  const controls = context && !context.mounted ? { "aria-controls": undefined } : {}
  return <CollapsiblePrimitive.CollapsibleTrigger {...props} {...controls} />
}

type CollapseContentProps = React.ComponentProps<typeof CollapsiblePrimitive.CollapsibleContent> & {
  innerClassName?: string
}

function CollapseContent({ className, innerClassName, children, onAnimationStart, onAnimationEnd, ...props }: CollapseContentProps) {
  return (
    <CollapsiblePrimitive.CollapsibleContent
      className={cn(collapseClass, className)}
      onAnimationStart={(event) => {
        markAnimating(event, true)
        onAnimationStart?.(event)
      }}
      onAnimationEnd={(event) => {
        markAnimating(event, false)
        onAnimationEnd?.(event)
      }}
      {...props}
    >
      <div className={innerClassName}>
        <ContentMountedMarker />
        {children}
      </div>
    </CollapsiblePrimitive.CollapsibleContent>
  )
}

type CollapseProps = CollapseContentProps & {
  open: boolean
}

function Collapse({ open, ...props }: CollapseProps) {
  return (
    <CollapseRoot open={open}>
      <CollapseContent {...props} />
    </CollapseRoot>
  )
}

export { Collapse, CollapseContent, CollapseRoot, CollapseTrigger }
