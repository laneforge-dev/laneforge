namespace Laneforge.Agents.Common.Hooks;

public static class TaskToolNames
{
    public const string Read = "task_read";
    public const string CheckItem = "task_check_item";
    public const string Update = "task_update";
    public const string Create = "task_create";
    public const string Attach = "task_attach";

    public const string Instructions =
        "If your lane works on a Laneforge task, read it with " + Read + ", tick checklist items with " + CheckItem
        + " as you finish them, keep its text current with " + Update + ", file follow-up work with " + Create
        + " and add files such as screenshots with " + Attach + ".";
}
