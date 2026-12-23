import { useCallback, useEffect, useRef, useState } from "react";
import type { HomeFilter } from "../../router/route";
import { replaceRoute, useRoute } from "../../router/useRoute";
import { noLaneStateFilter, type LaneStateFilter } from "./laneFilter";

const needsYouFilter: ReadonlySet<LaneStateFilter> = new Set(["needs-you"]);

function filterOfRoute(filter: HomeFilter | undefined): ReadonlySet<LaneStateFilter> {
  return filter === "needs-you" ? needsYouFilter : noLaneStateFilter;
}

export function useHomeFilter(): [ReadonlySet<LaneStateFilter>, (filter: ReadonlySet<LaneStateFilter>) => void] {
  const route = useRoute();
  const routeFilter = route.name === "home" ? route.filter : undefined;
  const [filter, setFilter] = useState(() => filterOfRoute(routeFilter));
  const appliedRoute = useRef(routeFilter);

  useEffect(() => {
    if (appliedRoute.current !== routeFilter) {
      appliedRoute.current = routeFilter;
      setFilter(filterOfRoute(routeFilter));
    }
  }, [routeFilter]);

  const changeFilter = useCallback(
    (next: ReadonlySet<LaneStateFilter>) => {
      setFilter(next);
      if (routeFilter !== undefined) {
        appliedRoute.current = undefined;
        replaceRoute({ name: "home" });
      }
    },
    [routeFilter]
  );

  return [filter, changeFilter];
}
