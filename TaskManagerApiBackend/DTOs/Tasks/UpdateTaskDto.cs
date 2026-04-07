namespace task_manger_api_backend.DTOs.Tasks
{
    public class UpdateTaskDto
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? Priority { get; set; }
        public DateTime? Deadline { get; set; }

        public string? Status { get; set; }

        public string? Comment { get; set; }

        public bool? IsIssueRaised { get; set; }

        public bool? IsFreezeToggle { get; set; }
    }
}
