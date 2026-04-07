using task_manager_api_backend.Enums;

namespace task_manager_api_backend.Models
{
    public class Task : BaseEntity
    {
        public string Title { get; set; } = null!;

        public string Description { get; set; } = null!;

        public string CategoryTag { get; set; } = null!;

        public string Priority { get; set; } = null!;

        public string Status { get; set; } = "ToDo";

        public DateTime Deadline { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public int CreatorId { get; set; }
        public User Creator { get; set; } = null!;

        public int AssigneeId { get; set; }
        public User Assignee { get; set; } = null!;

        public ICollection<TaskAssignee> TaskAssignees { get; set; } = new List<TaskAssignee>();

        public bool IsFrozen { get; set; } = false;

        public bool IsDeleted { get; set; } = false;

        public DateTime? DeletedAt { get; set; }

        public int? DeletedByUserId { get; set; }
        public User DeletedByUser { get; set; } = null!;

        public ICollection<Log> Logs { get; set; } = new List<Log>();
    }
}
