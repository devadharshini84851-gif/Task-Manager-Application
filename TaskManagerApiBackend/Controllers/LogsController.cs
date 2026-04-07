using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Logs;
using task_manager_api_backend.Enums;
using task_manager_api_backend.Extensions;
using task_manger_api_backend.DTOs.Logs;
using task_manger_api_backend.Services.Logs;

namespace task_manager_api_backend.Controllers
{
    [ApiController]
    [Route("api/logs")]
    [Authorize]
    public class LogsController : ControllerBase
    {
        private readonly ILogService _logService;
        public LogsController(ILogService logService) { _logService = logService; }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetLogs()
        {
            var userId = User.GetUserId();
            var role = User.GetUserRole();
            var logs=await _logService.GetLogsAsync(userId, role);
            return Ok(logs);
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> GetLogById(int id)
        {
            var userId = User.GetUserId();
            var role = User.GetUserRole();
            var log = await _logService.GetLogByIdAsync(id, userId, role);
            if(log==null) return NotFound(new {message="Log Not Found | Access Denied"});
            return Ok(log);
        }

        [HttpGet("{userId:int}/logs")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUserLogs(int userId)
        {
            var logs = await _logService.GetLogsByUserAsync(userId);
            return Ok(logs);
        }

        [HttpGet("summary")]
        [Authorize]
        public async Task<IActionResult> GetLogSummary()
        {
            var userId = User.GetUserId();
            var role = User.GetUserRole();
            var summary = await _logService.GetLogSummaryAsync(userId, role);
            return Ok(summary);
        }

        [HttpGet("menu")]
        [Authorize]
        public async Task<IActionResult> GetLogsFilter([FromQuery] string? actiontype, [FromQuery] string? previoustatus, [FromQuery] string? currentstatus, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] string? sortColumn = null, [FromQuery] string? sortDirection = null)
        {
            var userId = User.GetUserId();
            var role=User.GetUserRole();
            var filter = new LogFilterDto
            {
                ActionType = actiontype,
                PreviousStatus = previoustatus,
                CurrentStatus = currentstatus,
                Search = search,
                Page = page,
                PageSize = pageSize,
                SortColumn = sortColumn,
                SortDirection = sortDirection
            };
            var result = await _logService.GetLogsFilterAsync(userId, role, filter);
            return Ok(result);

        }
    }
}
