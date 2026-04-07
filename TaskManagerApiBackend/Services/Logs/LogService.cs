using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Runtime.CompilerServices;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Logs;
using task_manager_api_backend.DTOs.Tasks;
using task_manager_api_backend.Models;
using task_manger_api_backend.DTOs.Logs;
using task_manger_api_backend.Services.Logs;
namespace task_manager_api_backend.Services.Logs
{
    public class LogService : ILogService
    {
        private readonly ApplicationDbContext _context;
        public LogService(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<List<LogResponseDto>> GetLogsAsync(int userId, string role)
        {
            var query = _context.Logs.AsQueryable();
            if (role == "Creator")
                query = query.Where(l => _context.Tasks.Any(t => t.Id == l.TaskItemId && t.CreatorId == userId));
            else if (role == "Assignee")
                query = query.Where(l => l.UpdatedByUserId == userId);
            return await query.OrderByDescending(l => l.UpdatedAt).Select(l => new LogResponseDto
            {
                Id = l.Id,
                TaskItemId = l.TaskItemId,
                ActionType = l.ActionType,
                PreviousStatus = l.PreviousStatus,
                CurrentStatus = l.CurrentStatus,
                Comment = l.Comment,
                UpdatedByUserId = l.UpdatedByUserId,
                UpdatedAt = l.UpdatedAt,
                TimeTakenHours = l.TimeTakenHours
            }).ToListAsync();
        }
        public async Task<LogResponseDto?> GetLogByIdAsync(int logId,int userId,string role)
        {
            var query = _context.Logs.AsQueryable();
            if (role == "Creator")
                query = query.Where(l => _context.Tasks.Any(t => t.Id == l.TaskItemId && t.CreatorId == userId));
            else if (role == "Assignee")
                query = query.Where(l => l.UpdatedByUserId == userId);
            return await query.Where(l=>l.Id==logId).Select(l => new LogResponseDto
            {
                Id = l.Id,
                TaskItemId = l.TaskItemId,
                ActionType = l.ActionType,
                PreviousStatus = l.PreviousStatus,
                CurrentStatus = l.CurrentStatus,
                Comment = l.Comment,
                UpdatedByUserId = l.UpdatedByUserId,
                UpdatedAt = l.UpdatedAt,
                TimeTakenHours = l.TimeTakenHours
            }).FirstOrDefaultAsync();
        }
        public async Task<List<LogResponseDto>> GetLogsByUserAsync(int targetUserId)
        {
            return await _context.Logs.Where(l => l.UpdatedByUserId == targetUserId).OrderByDescending(l => l.UpdatedAt).Select(l => new LogResponseDto
            {
                Id = l.Id,
                TaskItemId = l.TaskItemId,
                ActionType = l.ActionType,
                PreviousStatus = l.PreviousStatus,
                CurrentStatus = l.CurrentStatus,
                Comment = l.Comment,
                UpdatedByUserId = l.UpdatedByUserId,
                UpdatedAt = l.UpdatedAt,
                TimeTakenHours = l.TimeTakenHours
            }).ToListAsync();
        }
        public async Task<LogSummaryDto> GetLogSummaryAsync(int userId,string role)
        {
            var query = _context.Logs.AsQueryable();
            if (role == "Creator")
                query = query.Where(l => _context.Tasks.Any(t => t.Id == l.TaskItemId && t.CreatorId == userId));
            else if (role == "Assignee")
                query = query.Where(l => l.UpdatedByUserId == userId);
            return await query.GroupBy(l => 1).Select(g => new LogSummaryDto
            {
                TotalLogs=g.Count(),
                CreatedToToDoCount=g.Count(l=>(l.PreviousStatus=="None"||l.PreviousStatus==null)&&l.CurrentStatus=="ToDo"),
                ToDoToInProgressCount= g.Count(l => l.PreviousStatus == "ToDo" && l.CurrentStatus == "InProgress"),
                InProgressToDoneCount = g.Count(l => l.PreviousStatus == "InProgress" && l.CurrentStatus == "Done"),
                DoneToApprovedCount = g.Count(l => l.PreviousStatus == "Done" && l.CurrentStatus == "Approved")
            }).FirstOrDefaultAsync() ?? new LogSummaryDto();
        }
        public async Task<PagedResult<LogResponseDto>> GetLogsFilterAsync(int userId,string role,LogFilterDto filter)
        {
            var query = _context.Logs.AsQueryable();
            if (role == "Creator")
                query = query.Where(l => _context.Tasks.Any(t => t.Id == l.TaskItemId && t.CreatorId == userId));
            else if (role == "Assignee")
                query = query.Where(l => l.UpdatedByUserId == userId);
            if (!string.IsNullOrWhiteSpace(filter.ActionType)) query = query.Where(l => l.ActionType== filter.ActionType);
            if (!string.IsNullOrWhiteSpace(filter.PreviousStatus)) query = query.Where(l=>l.PreviousStatus==filter.PreviousStatus);
            if (!string.IsNullOrWhiteSpace(filter.CurrentStatus)) query = query.Where(l => l.CurrentStatus == filter.CurrentStatus);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var search = filter.Search.ToLower();
                query = query.Where(l=>l.Comment.ToLower().Contains(search));
            }
            var totalCount = await query.CountAsync();
            bool desc = string.Equals(filter.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
            IOrderedQueryable<Models.Log> ordered = filter.SortColumn?.ToLower() switch
            {
                "id" => desc ? query.OrderByDescending(l => l.Id) : query.OrderBy(l => l.Id),
                "taskitemid" => desc ? query.OrderByDescending(l => l.TaskItemId) : query.OrderBy(l => l.TaskItemId),
                "actiontype" => desc ? query.OrderByDescending(l => l.ActionType) : query.OrderBy(l => l.ActionType),
                "updatedat" => desc ? query.OrderByDescending(l => l.UpdatedAt) : query.OrderBy(l => l.UpdatedAt),
                _ => query.OrderByDescending(l => l.UpdatedAt)
            };
            var items = await ordered
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(l => new LogResponseDto
            {
                Id = l.Id,
                TaskItemId = l.TaskItemId,
                ActionType = l.ActionType,
                PreviousStatus = l.PreviousStatus,
                CurrentStatus = l.CurrentStatus,
                Comment = l.Comment,
                UpdatedByUserId = l.UpdatedByUserId,
                UpdatedAt = l.UpdatedAt,
                TimeTakenHours = l.TimeTakenHours
            }).ToListAsync();
            return new PagedResult<LogResponseDto> { Items = items, Page = filter.Page, PageSize = filter.PageSize, TotalCount = totalCount };
        }

    }
}
