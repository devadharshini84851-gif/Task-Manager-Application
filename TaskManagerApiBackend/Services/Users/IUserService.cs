using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Users;

namespace task_manager_api_backend.Services.Users
{
    public interface IUserService
    {
        Task<PagedResult<UserResponseDto>> GetUsersFilterAsync(UserFilterDto filter);
    }
}
