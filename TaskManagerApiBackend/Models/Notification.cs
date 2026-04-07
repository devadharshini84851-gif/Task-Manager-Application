using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using task_manager_api_backend.Helpers;

namespace task_manager_api_backend.Models
{
    public class Notification
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }

        [Required]
        [MaxLength(500)]
        public string Message { get; set; } = null!;

        [MaxLength(50)]
        public string Type { get; set; } = null!;

        public int? ReferenceId { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = TimeHelper.Now;

        [ForeignKey("UserId")]
        public User User { get; set; } = null!;
    }
}
