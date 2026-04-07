using System.Threading.Tasks;
using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Logs;
using task_manager_api_backend.DTOs.Tasks;
using task_manger_api_backend.DTOs.Tasks;

namespace task_manager_api_backend.Services.Tasks
{
    public interface ITaskService
    {
        Task<List<TaskDto>> GetTasksAsync(int userId, string role);
        Task<TaskDto> GetTaskByIdAsync(int taskId,int userId, string role);

        Task<int> CreateTaskAsync(CreateTaskDto request, int creatorId);
        Task<bool> UpdateTaskAsync(int taskId, UpdateTaskDto request, int userId, string role);
        Task<List<LogResponseDto>> GetTaskLogsAsync(int taskId, int userId, string role);

        Task<TaskSummaryDto> GetTaskSummaryAsync(int userId, string role);

        Task<PagedResult<TaskDto>> GetTasksFilterAsync(int userId,string role,TaskFilterDto filter);
        Task<bool> SoftDeleteTaskAsync(int taskId, int userId, string role);

    }
}
