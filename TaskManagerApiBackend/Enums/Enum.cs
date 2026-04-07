namespace task_manager_api_backend.Enums
{
    public enum UserRole
    {
        Admin,
        Creator,
        Assignee
    }

    public enum TaskScenario
    {
        ToDo,
        InProgress,
        Done,
        Approved
    }

    public enum TaskPriority
    {
        Low,
        Medium,
        High
    }

    public enum ReportType
    {
        Task,
        User
    }
    public enum LogActionType
    {
        TaskCreated,
        TaskDeleted,

        StatusChanged,

        TaskUpdated,

        IssueRaised,
        IssueResolved
    }
}
