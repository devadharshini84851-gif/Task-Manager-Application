using System.ComponentModel.DataAnnotations.Schema;
using task_manager_api_backend.Enums;

namespace task_manager_api_backend.Models
{
    public class Log : BaseEntity
    {
        [NotMapped]
        public new DateTime CreatedAt { get; set; }

        public int TaskItemId { get; set; }
        public Task TaskItemNavigation { get; set; } = null!;

        public string? ActionType { get; set; }

        public string? PreviousStatus { get; set; }

        public string? CurrentStatus { get; set; }

        public string? Comment { get; set; }

        public int UpdatedByUserId { get; set; }
        public User UpdatedByUser { get; set; } = null!;

        public DateTime UpdatedAt { get; set; }

        public int? TimeTakenHours { get; set; }
    }
}
