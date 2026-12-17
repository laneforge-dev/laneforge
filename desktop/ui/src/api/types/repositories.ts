export interface Repository {
  id: string;
  name: string;
  path: string;
  baseBranch: string;
  mainLaneId: string;
  registeredAt: string;
}

export interface RepositoryBranch {
  name: string;
  headCommit: string;
  isBase: boolean;
  isLane: boolean;
}

export interface RepositoryBranches {
  repositoryId: string;
  baseBranch: string;
  branches: RepositoryBranch[];
}

export interface DiscoveredRepository {
  path: string;
  name: string;
  relativePath: string;
  branch: string | null;
  lastCommitAt: string | null;
  baseBranch: string | null;
  repositoryId: string | null;
}

export interface DiscoverRepositoriesResponse {
  path: string;
  maxDepth: number;
  repositories: DiscoveredRepository[];
}

export interface RegisterRepositoryRequest {
  path: string;
  baseBranch?: string | null;
}
