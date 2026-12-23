import * as React from "react"
import { transitionRegionAttribute } from "@/lib/motion"

type PageTransitionProps = React.ComponentProps<"div"> & {
  name?: string
}

function PageTransition({ name = "page", ...props }: PageTransitionProps) {
  return <div {...{ [transitionRegionAttribute]: name }} {...props} />
}

export { PageTransition }
