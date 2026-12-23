import type { BrowserContext, Request } from "@playwright/test";

export const duplicateWindowMs = 250;

export const knownDuplicateRequests: RegExp[] = [];

export const knownConsoleErrors: RegExp[] = [];

export class PageGuards {
  readonly problems: string[] = [];
  private readonly consoleAllowed: RegExp[] = [...knownConsoleErrors];
  private readonly duplicatesAllowed: RegExp[] = [...knownDuplicateRequests];
  private readonly lastGet = new Map<string, number>();
  private enabled = true;

  constructor(
    context: BrowserContext,
    private readonly hostOrigin: () => string
  ) {
    context.on("console", (message) => {
      if (message.type() === "error") {
        this.report(`console error: ${message.text()}`, this.consoleAllowed);
      }
    });
    context.on("weberror", (error) => this.report(`unhandled error: ${error.error().stack ?? error.error().message}`, this.consoleAllowed));
    context.on("request", (request) => this.onRequest(request));
  }

  allowConsoleError(pattern: RegExp): void {
    this.consoleAllowed.push(pattern);
  }

  allowDuplicateRequest(pattern: RegExp): void {
    this.duplicatesAllowed.push(pattern);
  }

  pause(): void {
    this.enabled = false;
  }

  resume(): void {
    this.enabled = true;
    this.lastGet.clear();
  }

  private onRequest(request: Request): void {
    if (request.isNavigationRequest() && request.frame().parentFrame() === null) {
      this.lastGet.clear();
      return;
    }

    if (!this.enabled || !request.url().startsWith(this.hostOrigin())) {
      return;
    }

    if (request.method() !== "GET") {
      this.lastGet.clear();
      return;
    }

    const url = request.url();
    const now = Date.now();
    const previous = this.lastGet.get(url);
    this.lastGet.set(url, now);
    const path = url.slice(this.hostOrigin().length);
    if (previous !== undefined && now - previous < duplicateWindowMs && !this.duplicatesAllowed.some((pattern) => pattern.test(path))) {
      this.problems.push(`duplicate GET within ${now - previous} ms: ${path}`);
    }
  }

  private report(problem: string, allowed: RegExp[]): void {
    if (this.enabled && !allowed.some((pattern) => pattern.test(problem))) {
      this.problems.push(problem);
    }
  }
}
