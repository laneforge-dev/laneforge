import { TasksWorkspace } from "./TasksWorkspace";

interface RepositoryTasksTabProps {
  repositoryId: string;
}

export function RepositoryTasksTab({ repositoryId }: RepositoryTasksTabProps) {
  return <TasksWorkspace key={repositoryId} repositoryId={repositoryId} />;
}
