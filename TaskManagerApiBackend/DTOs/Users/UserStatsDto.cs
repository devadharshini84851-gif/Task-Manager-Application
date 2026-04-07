namespace task_manager_api_backend.DTOs.Users
{
    public class UserStatsDto
    {
        public int TotalLogs { get; set; }
        public int TotalTasks { get; set;  }
        public int ToDoCount { get; set; }
        public int InProgressCount { get; set; }
        public int DoneCount { get; set;  }
        public int ApprovedCount { get; set; }
        public string Role { get; set; } = null!;
    }
}
