namespace task_manger_api_backend.DTOs.Logs
{
    public class LogSummaryDto
    {
        public int TotalLogs { get; set; }
        public int CreatedToToDoCount { get; set; }
        public int ToDoToInProgressCount { get; set; }
        public int InProgressToDoneCount { get; set; }
        public int DoneToApprovedCount { get; set; }

    }
}
