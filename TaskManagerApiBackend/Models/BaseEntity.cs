using task_manager_api_backend.Helpers;

namespace task_manager_api_backend.Models
{
    public abstract class BaseEntity
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; } = TimeHelper.Now;
    }
}
