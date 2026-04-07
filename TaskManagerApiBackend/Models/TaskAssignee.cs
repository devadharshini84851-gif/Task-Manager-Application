namespace task_manager_api_backend.Models
{
    public class TaskAssignee
    {
        public int TaskId { get; set; }
        public Task Task { get; set; } = null!;

        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
