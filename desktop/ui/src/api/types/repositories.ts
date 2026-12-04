export interface Repository {
  id: string;
  name: string;
  path: string;
  baseBranch: string;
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

export interface RegisterRepositoryRequest {
  path: string;
  baseBranch?: string | null;
}
