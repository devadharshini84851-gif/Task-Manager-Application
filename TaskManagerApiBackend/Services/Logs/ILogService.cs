using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Logs;
using task_manager_api_backend.DTOs.Tasks;
using task_manger_api_backend.DTOs.Logs;

namespace task_manger_api_backend.Services.Logs
{
    public interface ILogService
    {
        Task<List<LogResponseDto>> GetLogsAsync(int userId, string role);
        Task<LogResponseDto?> GetLogByIdAsync(int logId, int userId, string role);

        Task<List<LogResponseDto>> GetLogsByUserAsync(int targetUserId);

        Task<LogSummaryDto> GetLogSummaryAsync(int userId, string role);

        Task<PagedResult<LogResponseDto>> GetLogsFilterAsync(int userId, string role, LogFilterDto filter);
    }
}
