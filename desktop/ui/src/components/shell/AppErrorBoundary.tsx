import { Component, type ErrorInfo, type ReactNode } from "react";
import { Button } from "@/components/ui/button";
import { t } from "@/i18n";
import { EmptyState } from "../EmptyState";

interface AppErrorBoundaryProps {
  children: ReactNode;
}

interface AppErrorBoundaryState {
  failed: boolean;
}

export class AppErrorBoundary extends Component<AppErrorBoundaryProps, AppErrorBoundaryState> {
  state: AppErrorBoundaryState = { failed: false };

  static getDerivedStateFromError(): AppErrorBoundaryState {
    return { failed: true };
  }

  componentDidCatch(error: Error, info: ErrorInfo): void {
    console.error(error, info.componentStack);
  }

  private readonly reload = () => {
    window.location.reload();
  };

  private readonly goHome = () => {
    window.location.hash = "#/home";
    this.setState({ failed: false });
  };

  render(): ReactNode {
    if (!this.state.failed) {
      return this.props.children;
    }

    return (
      <div role="alert" className="flex h-full min-h-screen bg-bg">
        <EmptyState
          title={t("app.crash.title")}
          body={t("app.crash.body")}
          action={
            <>
              <Button variant="outline" size="sm" onClick={this.goHome}>{t("app.crash.home")}</Button>
              <Button size="sm" onClick={this.reload}>{t("app.crash.reload")}</Button>
            </>
          }
        />
      </div>
    );
  }
}
