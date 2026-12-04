import type { HostConnection } from "./hostConnection";

export interface HealthResponse {
  status: string;
  version: string;
}

export async function getHealth(connection: HostConnection): Promise<HealthResponse> {
  const response = await fetch(`http://127.0.0.1:${connection.port}/api/health`, {
    headers: { Authorization: `Bearer ${connection.token}` }
  });
  if (!response.ok) {
    throw new Error(`Health check failed with ${response.status}`);
  }

  return (await response.json()) as HealthResponse;
}
