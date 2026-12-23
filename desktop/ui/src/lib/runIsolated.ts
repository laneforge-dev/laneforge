export function runIsolated(label: string, run: () => void | Promise<void>): void {
  const logFailure = (error: unknown) => console.error(`${label} failed`, error);
  try {
    run()?.catch(logFailure);
  } catch (error) {
    logFailure(error);
  }
}
