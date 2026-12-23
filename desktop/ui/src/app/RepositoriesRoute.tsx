import type { ComponentProps } from "react";
import { RepositoriesPage } from "../features/repositories/RepositoriesPage";
import { AppLanePanes } from "./AppLanePanes";

export function RepositoriesRoute(props: ComponentProps<typeof RepositoriesPage>) {
  return (
    <AppLanePanes>
      <RepositoriesPage {...props} />
    </AppLanePanes>
  );
}
