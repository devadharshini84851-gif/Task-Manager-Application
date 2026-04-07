using System.ComponentModel.DataAnnotations.Schema;
using task_manager_api_backend.Enums;

namespace task_manager_api_backend.Models
{
    public class Report : BaseEntity
    {
        [NotMapped]
        public new DateTime CreatedAt { get; set; }

        public string Type { get; set; }

        public int ReferenceId { get; set; }

        public string FilePath { get; set; } = null!;

        public DateTime GeneratedAt { get; set; }

        public int GeneratedByUserId { get; set; }
        public User GeneratedByUser { get; set; } = null!;
    }
}
