using task_manager_api_backend.DTOs.Auth;

namespace task_manager_api_backend.Services.Auth
{
    public interface IAuthService
    {
        Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
        Task<bool> ChangePasswordAsync(int userId, string newPassword);
    }
}
