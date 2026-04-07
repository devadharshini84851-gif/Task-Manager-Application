namespace task_manager_api_backend.DTOs.Tasks
{
    public class CreateTaskDto
    {
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string CategoryTag { get; set; } = null!;

        public string Priority { get; set; } = null!;

        public DateTime Deadline { get; set; }
        public int AssigneeId { get; set; }
        public List<int>? AssigneeIds { get; set; }
        public string? Comment { get; set; }
    }
}
