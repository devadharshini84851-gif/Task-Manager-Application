namespace task_manager_api_backend.DTOs.Logs
{
    public class LogResponseDto
    {
        public int Id { get; set;  }
        public int TaskItemId { get; set; }
        public string ActionType { get; set; } = null!;
        public string? PreviousStatus { get; set; } = null!;
        public string CurrentStatus { get; set; } = null!;
        public string Comment { get; set; } = null!;
        public int UpdatedByUserId { get; set; }
        public DateTime UpdatedAt { get; set;  }

        public int? TimeTakenHours {get; set;}

    }
}
