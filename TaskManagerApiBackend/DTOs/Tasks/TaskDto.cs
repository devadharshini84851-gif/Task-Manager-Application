namespace task_manager_api_backend.DTOs.Tasks
{
    public class TaskDto
    {
        public int Id { get; set;  }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string CategoryTag { get; set; } = null!;

        public string Priority { get; set; } = null!;
        public string Status { get; set; } = null!;
        public DateTime Deadline { get; set;  }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
        public int CreatorId { get; set; }
        public int AssigneeId { get; set; }
        public string CreatorName { get; set; } = null!;
        public string AssigneeName { get; set; } = null!;

        public List<int> AssigneeIds { get; set; } = new();
        public List<string> AssigneeNames { get; set; } = new();

        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
        public double TotalHours { get; set; }
        public bool IsFrozen { get; set; }
    }
}
