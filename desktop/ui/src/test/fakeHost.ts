import { vi } from "vitest";
import { ApiClient } from "../api/apiClient";
import { hostStore } from "../state/stores";

export interface FakeResponse {
  status?: number;
  body?: unknown;
}

export type FakeRoutes = Record<string, FakeResponse | ((init: RequestInit | undefined, url: URL) => FakeResponse)>;

export function connectFakeHost(routes: FakeRoutes) {
  const fetcher = vi.fn(async (input: string | URL | Request, init?: RequestInit) => {
    const url = new URL(String(input));
    const key = `${init?.method ?? "GET"} ${url.pathname}`;
    const route = routes[key];
    const response = typeof route === "function" ? route(init, url) : route ?? { status: 404, body: { title: "Not found" } };
    const status = response.status ?? 200;
    return new Response(status === 204 ? null : JSON.stringify(response.body ?? {}), {
      status,
      headers: { "Content-Type": "application/json" }
    });
  });
  const client = new ApiClient({ port: 4000, token: "test" }, fetcher as unknown as typeof fetch);
  hostStore.set({ kind: "connected", client, streamConnected: true });
  return fetcher;
}
