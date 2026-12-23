namespace Laneforge.Contracts.Sessions.Models;

[EnumText]
public enum PendingInputActionContract
{
    [Text("use-tool")] UseTool,
    [Text("run-command")] RunCommand,
    [Text("edit-file")] EditFile,
    [Text("write-file")] WriteFile,
    [Text("apply-file-changes")] ApplyFileChanges,
    [Text("fetch-page")] FetchPage,
    [Text("search-web")] SearchWeb,
    [Text("answer-questions")] AnswerQuestions,
    [Text("review-plan")] ReviewPlan,
    [Text("provide-server-input")] ProvideServerInput
}
