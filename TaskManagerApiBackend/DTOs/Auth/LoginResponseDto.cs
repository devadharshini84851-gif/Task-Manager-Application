namespace task_manager_api_backend.DTOs.Auth
{
    public class LoginResponseDto
    {
        public string Token { get; set; } = null!;

        public int UserId { get; set; }
        public string Email { get; set; } = null!;
        public string Role { get; set; } = null!;
        public bool FirstTimeLogin { get; set; }


    }
}
