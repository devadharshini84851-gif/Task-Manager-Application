namespace task_manager_api_backend.DTOs.Tasks
{
    public class TaskSummaryDto
    {
        public int TotalTasks { get; set; }
        public int ToDoCount { get; set; }
        public int InProgressCount { get; set; }
        public int DoneCount { get; set; }
        public int ApprovedCount { get; set; }
        public int OverdueCount { get; set; }
        public string Role { get; set; } = null!;
    }
}
