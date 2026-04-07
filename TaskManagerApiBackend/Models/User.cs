using task_manager_api_backend.Enums;

namespace task_manager_api_backend.Models
{
    public class User : BaseEntity
    {
        public string FullName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string PasswordHash { get; set; } = null!;

        public string Role { get; set; } = null!;

        public bool IsActive { get; set; } = true;

        public bool FirstTimeLogin { get; set; } = true;

        public ICollection<Task> CreatedTasks { get; set; } = new List<Task>();

        public ICollection<Task> AssignedTasks { get; set; } = new List<Task>();

        public ICollection<TaskAssignee> TaskAssignees { get; set; } = new List<TaskAssignee>();

        public ICollection<Log> Logs { get; set; } = new List<Log>();

        public ICollection<Report> GeneratedReports { get; set; } = new List<Report>();
    }
}
