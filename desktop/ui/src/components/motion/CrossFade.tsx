import * as React from "react"
import { cn } from "@/lib/utils"
import { useEnterOnChange, type EnterMotion, type MotionDuration } from "@/lib/motion"

type CrossFadeProps = Omit<React.ComponentProps<"div">, "ref"> & {
  value: unknown
  motion?: EnterMotion
  duration?: MotionDuration
}

function CrossFade({ value, motion = "rise", duration = "base", children, ...props }: CrossFadeProps) {
  const element = React.useRef<HTMLDivElement>(null)
  useEnterOnChange(element, value, motion, duration)
  return (
    <div ref={element} data-slot="cross-fade" {...props}>
      {children}
    </div>
  )
}

type AnimatedValueProps = Omit<React.ComponentProps<"span">, "ref"> & {
  value: unknown
  motion?: EnterMotion
}

function AnimatedValue({ value, motion = "tick", children, className, ...props }: AnimatedValueProps) {
  const element = React.useRef<HTMLSpanElement>(null)
  useEnterOnChange(element, value, motion, motion === "tick" ? "fast" : "base")
  return (
    <span ref={element} data-slot="animated-value" className={cn("inline-block", className)} {...props}>
      {children}
    </span>
  )
}

export { AnimatedValue, CrossFade }
