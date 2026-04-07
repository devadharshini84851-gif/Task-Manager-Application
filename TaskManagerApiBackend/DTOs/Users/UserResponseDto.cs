namespace task_manager_api_backend.DTOs.Users
{
    public class UserResponseDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string Role { get; set; } = null!;

        public bool IsActive { get; set; }

        public bool FirstTimeLogin { get; set;  }

        public DateTime CreatedAt { get; set; }
    }
}
