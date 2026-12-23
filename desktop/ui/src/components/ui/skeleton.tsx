import { cn } from "@/lib/utils"

function Skeleton({ className, ...props }: React.ComponentProps<"div">) {
  return (
    <div
      data-slot="skeleton"
      aria-hidden="true"
      className={cn("animate-skeleton-pulse rounded-sm bg-soft motion-reduce:animate-none", className)}
      {...props}
    />
  )
}

export { Skeleton }
