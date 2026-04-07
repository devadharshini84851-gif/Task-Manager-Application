using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Transactions;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Logs;
using task_manager_api_backend.DTOs.Tasks;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Models;
using task_manger_api_backend.DTOs.Tasks;

namespace task_manager_api_backend.Services.Tasks
{
    
    public class TaskService : ITaskService
    {
        private readonly ApplicationDbContext _context;
        public TaskService(ApplicationDbContext context) {
            _context = context;
        }
        public async Task<List<TaskDto>> GetTasksAsync(int userId,string role)
        {
            var query = _context.Tasks.AsQueryable();
            if (role == "Creator") query = query.Where(t => t.Creator.Id == userId);
            else if (role == "Assignee") query = query.Where(t => t.AssigneeId == userId || t.TaskAssignees.Any(ta => ta.UserId == userId));
            var now = TimeHelper.Now;
            var tasks=await query.OrderBy(t=>t.Deadline).Select(t=> new TaskDto
            {
                Id=t.Id,
                Title=t.Title,
                Description=t.Description,
                CategoryTag=t.CategoryTag,
                Priority=t.Priority,
                Status=t.IsDeleted ? "Deleted" : (t.Status != "Done" && t.Status != "Approved" && t.Deadline < now) ? "Overdue" : t.Status,
                Deadline=t.Deadline,
                CreatedAt=t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                CreatorId=t.CreatorId,
                AssigneeId=t.AssigneeId,
                CreatorName=t.Creator.FullName,
                AssigneeName=t.Assignee.FullName,
                AssigneeIds=t.TaskAssignees.Select(ta => ta.UserId).ToList(),
                AssigneeNames=t.TaskAssignees.Select(ta => ta.User.FullName).ToList(),
                IsDeleted=t.IsDeleted,
                DeletedAt=t.DeletedAt,
                TotalHours = Math.Round(
                    (t.IsDeleted ? (t.DeletedAt ?? now) :
                     (t.Status == "Done" || t.Status == "Approved") ? (t.UpdatedAt ?? now) : now)
                    .Subtract(t.CreatedAt).TotalDays * 6, 1),
                IsFrozen=t.IsFrozen
            }).ToListAsync();
            return tasks;
        }
        public async Task<TaskDto?> GetTaskByIdAsync(int taskId,int userId,string role)
        {
            var query = _context.Tasks.AsQueryable();
            if (role == "Creator") query=query.Where(t => t.CreatorId == userId);
            else if (role == "Assignee") query=query.Where(t => t.AssigneeId == userId || t.TaskAssignees.Any(ta => ta.UserId == userId));
            var now = TimeHelper.Now;
            var task = await query.Where(t => t.Id == taskId).Select(t => new TaskDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                CategoryTag = t.CategoryTag,
                Priority = t.Priority,
                Status = t.IsDeleted ? "Deleted" : (t.Status != "Done" && t.Status != "Approved" && t.Deadline < now) ? "Overdue" : t.Status,
                Deadline = t.Deadline,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                CreatorId = t.CreatorId,
                AssigneeId = t.AssigneeId,
                CreatorName = t.Creator.FullName,
                AssigneeName = t.Assignee.FullName,
                AssigneeIds = t.TaskAssignees.Select(ta => ta.UserId).ToList(),
                AssigneeNames = t.TaskAssignees.Select(ta => ta.User.FullName).ToList(),
                IsDeleted = t.IsDeleted,
                DeletedAt = t.DeletedAt,
                TotalHours = Math.Round(
                    (t.IsDeleted ? (t.DeletedAt ?? now) :
                     (t.Status == "Done" || t.Status == "Approved") ? (t.UpdatedAt ?? now) : now)
                    .Subtract(t.CreatedAt).TotalDays * 6, 1),
                IsFrozen = t.IsFrozen
            }).FirstOrDefaultAsync();
            return task;
        }
        public async Task<int> CreateTaskAsync(CreateTaskDto request, int creatorId)
        {
            var allAssigneeIds = new List<int>();
            if (request.AssigneeIds != null && request.AssigneeIds.Count > 0)
                allAssigneeIds = request.AssigneeIds.Distinct().ToList();
            else
                allAssigneeIds.Add(request.AssigneeId);

            foreach (var aid in allAssigneeIds)
            {
                var assignee = await _context.Users.FindAsync(aid);
                if (assignee == null || !assignee.IsActive) throw new Exception($"Invalid or Inactive Assignee (ID: {aid})");
            }

            var task = new Models.Task
            {
                  Title = request.Title,
                    Description = request.Description,
                    CategoryTag = request.CategoryTag,
                    Priority = request.Priority,
                    Status = "ToDo",
                    Deadline = DateTime.SpecifyKind(request.Deadline, DateTimeKind.Local),
                    CreatedAt = TimeHelper.Now,
                    UpdatedAt=null,
                    CreatorId = creatorId,
                    AssigneeId = allAssigneeIds.First(),
                    IsDeleted=false,
                    DeletedAt=null,
                    DeletedByUserId=null
            };
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            foreach (var aid in allAssigneeIds)
            {
                _context.TaskAssignees.Add(new TaskAssignee { TaskId = task.Id, UserId = aid });
            }
            await _context.SaveChangesAsync();

            return task.Id;
        }
        public async Task<bool> UpdateTaskAsync(int taskId, UpdateTaskDto request, int userId, string role)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            var task = await _context.Tasks.Include(t => t.TaskAssignees).FirstOrDefaultAsync(t => t.Id == taskId);
            if (task == null) throw new Exception("Task not found");
            if (role == "Creator" && task.CreatorId != userId) throw new Exception("Access denied");
            if (role == "Assignee" && task.AssigneeId != userId && !task.TaskAssignees.Any(ta => ta.UserId == userId))
                throw new Exception("Access denied");

            if (request.IsFreezeToggle == true)
            {
                if (role != "Creator" && role != "Admin") throw new Exception("Only Creator or Admin can freeze/unfreeze");
                if (role == "Creator" && task.CreatorId != userId) throw new Exception("Access denied");
                if (string.IsNullOrWhiteSpace(request.Comment)) throw new Exception("Comment is required for freeze/unfreeze");

                task.IsFrozen = !task.IsFrozen;
                task.UpdatedAt = TimeHelper.Now;

                var freezeAction = task.IsFrozen ? "TaskFrozen" : "TaskUnfrozen";
                var lastLogTime = await _context.Logs.Where(l => l.TaskItemId == task.Id).OrderByDescending(l => l.UpdatedAt).Select(l => (DateTime?)l.UpdatedAt).FirstOrDefaultAsync() ?? task.CreatedAt;
                var log = new Log
                {
                    TaskItemId = task.Id,
                    ActionType = freezeAction,
                    PreviousStatus = task.Status,
                    CurrentStatus = task.Status,
                    Comment = request.Comment,
                    UpdatedByUserId = userId,
                    UpdatedAt = TimeHelper.Now,
                    TimeTakenHours = (int)Math.Round((TimeHelper.Now - lastLogTime).TotalHours)
                };
                _context.Logs.Add(log);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }

            if (role == "Assignee" && task.IsFrozen)
                throw new Exception("This task is frozen. You cannot update it.");

            var previousStatus = task.Status;

            if (role == "Creator" || role == "Admin")
            {
                if (request.Title != null) task.Title = request.Title;
                if (request.Description != null) task.Description = request.Description;
                if (request.Priority != null) task.Priority = request.Priority;
                if (request.Deadline.HasValue) task.Deadline = request.Deadline.Value;
                if (request.Status != null) task.Status = request.Status;
            }
            else if (role == "Assignee")
            {
                if (request.Status == null) throw new Exception("Status required");
                task.Status = request.Status;
            }
            task.UpdatedAt = TimeHelper.Now;
            string actionType;

            if (request.IsIssueRaised == true) actionType = "IssueRaised";
            else if (previousStatus != task.Status) actionType = "StatusChanged";
            else actionType = "TaskUpdated";
  
            var lastLogTime2 = await _context.Logs.Where(l => l.TaskItemId == task.Id).OrderByDescending(l => l.UpdatedAt).Select(l => (DateTime?)l.UpdatedAt).FirstOrDefaultAsync() ?? task.CreatedAt;
            var updateLog = new Log
            {
                TaskItemId = task.Id,
                ActionType = actionType,
                PreviousStatus = previousStatus ?? "None",
                CurrentStatus = task.Status,
                Comment = request.Comment ?? actionType,
                UpdatedByUserId = userId,
                UpdatedAt = TimeHelper.Now,
                TimeTakenHours = (int)Math.Round((TimeHelper.Now - lastLogTime2).TotalHours)
            };

            _context.Logs.Add(updateLog);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        public async Task<List<LogResponseDto>> GetTaskLogsAsync(int taskId, int userId, string role)
        {
            var task = await _context.Tasks.Include(t => t.TaskAssignees).FirstOrDefaultAsync(t => t.Id == taskId);
            if (task == null) throw new Exception("Task not found");
            if (role == "Creator" && task.CreatorId != userId) throw new Exception("Access Denied");
            if (role == "Assignee" && task.AssigneeId != userId && !task.TaskAssignees.Any(ta => ta.UserId == userId)) throw new Exception("Access Denied");
            return await _context.Logs.Where(l => l.TaskItemId == taskId).OrderByDescending(l => l.UpdatedAt).Select(l => new LogResponseDto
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
        public async Task<TaskSummaryDto> GetTaskSummaryAsync(int userId,string role)
        {
            var query = _context.Tasks.AsQueryable();
            if (role == "Creator") query = query.Where(t => t.CreatorId == userId);
            else if(role=="Assignee") query=query.Where(t=>t.AssigneeId == userId || t.TaskAssignees.Any(ta => ta.UserId == userId));
            var now = TimeHelper.Now;
            return await query.GroupBy(t => 1).Select(g => new TaskSummaryDto
            {
                TotalTasks=g.Count(),
                ToDoCount=g.Count(t=>t.Status=="ToDo" && t.Deadline >= now),
                InProgressCount = g.Count(t => t.Status == "InProgress" && t.Deadline >= now),
                DoneCount= g.Count(t => t.Status == "Done"),
                ApprovedCount = g.Count(t => t.Status == "Approved"),
                OverdueCount = g.Count(t => !t.IsDeleted && t.Status != "Done" && t.Status != "Approved" && t.Deadline < now)

            }).FirstOrDefaultAsync()??new TaskSummaryDto();
        }
        public async Task<PagedResult<TaskDto>> GetTasksFilterAsync(int userId,string role,TaskFilterDto filter)
        {
            var query=_context.Tasks.AsQueryable();
            if (role == "Creator") query = query.Where(t => t.CreatorId == userId);
            else if(role=="Assignee") query=query.Where(t=>t.AssigneeId==userId || t.TaskAssignees.Any(ta => ta.UserId == userId));
            if(!string.IsNullOrWhiteSpace(filter.Priority)) query=query.Where(t=>t.Priority==filter.Priority);
            if(!string.IsNullOrWhiteSpace(filter.Status) && filter.Status != "Overdue") query=query.Where(t=>t.Status==filter.Status);
            if(filter.Status == "Overdue") query=query.Where(t=> !t.IsDeleted && t.Status != "Done" && t.Status != "Approved" && t.Deadline < TimeHelper.Now);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var search=filter.Search.ToLower();
                query=query.Where(t=>t.Title.ToLower().Contains(search)||t.Description.ToLower().Contains(search)||t.CategoryTag.ToLower().Contains(search));
            }
            if (filter.FromDate.HasValue) query = query.Where(t => t.Deadline >= filter.FromDate.Value);
            if (filter.ToDate.HasValue) query = query.Where(t => t.Deadline <= filter.ToDate.Value);
            var totalCount = await query.CountAsync();
            var now = TimeHelper.Now;
            bool desc = string.Equals(filter.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
            IOrderedQueryable<Models.Task> ordered = filter.SortColumn?.ToLower() switch
            {
                "id" => desc ? query.OrderByDescending(t => t.Id) : query.OrderBy(t => t.Id),
                "title" => desc ? query.OrderByDescending(t => t.Title) : query.OrderBy(t => t.Title),
                "priority" => desc ? query.OrderByDescending(t => t.Priority) : query.OrderBy(t => t.Priority),
                "status" => desc ? query.OrderByDescending(t => t.Status) : query.OrderBy(t => t.Status),
                "deadline" => desc ? query.OrderByDescending(t => t.Deadline) : query.OrderBy(t => t.Deadline),
                "creatorname" => desc ? query.OrderByDescending(t => t.Creator.FullName) : query.OrderBy(t => t.Creator.FullName),
                "assigneename" => desc ? query.OrderByDescending(t => t.Assignee.FullName) : query.OrderBy(t => t.Assignee.FullName),
                "totalhours" => desc ? query.OrderByDescending(t => EF.Functions.DateDiffDay(t.CreatedAt,
                    t.IsDeleted ? (t.DeletedAt ?? now) :
                    (t.Status == "Done" || t.Status == "Approved") ? (t.UpdatedAt ?? now) : now))
                    : query.OrderBy(t => EF.Functions.DateDiffDay(t.CreatedAt,
                    t.IsDeleted ? (t.DeletedAt ?? now) :
                    (t.Status == "Done" || t.Status == "Approved") ? (t.UpdatedAt ?? now) : now)),
                "createdat" => desc ? query.OrderByDescending(t => t.CreatedAt) : query.OrderBy(t => t.CreatedAt),
                _ => query.OrderByDescending(t => t.Deadline)
            };
            var items = await ordered
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(t=>new TaskDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                CategoryTag = t.CategoryTag,
                Priority = t.Priority,
                Status = t.IsDeleted ? "Deleted" : (t.Status != "Done" && t.Status != "Approved" && t.Deadline < now) ? "Overdue" : t.Status,
                Deadline = t.Deadline,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                CreatorId = t.CreatorId,
                AssigneeId = t.AssigneeId,
                CreatorName = t.Creator.FullName,
                AssigneeName = t.Assignee.FullName,
                AssigneeIds = t.TaskAssignees.Select(ta => ta.UserId).ToList(),
                AssigneeNames = t.TaskAssignees.Select(ta => ta.User.FullName).ToList(),
                IsDeleted = t.IsDeleted,
                DeletedAt = t.DeletedAt,
                TotalHours = Math.Round(
                    (t.IsDeleted ? (t.DeletedAt ?? now) :
                     (t.Status == "Done" || t.Status == "Approved") ? (t.UpdatedAt ?? now) : now)
                    .Subtract(t.CreatedAt).TotalDays * 6, 1),
                IsFrozen = t.IsFrozen
            }).ToListAsync();
            return new PagedResult<TaskDto> { Items = items, Page = filter.Page, PageSize = filter.PageSize, TotalCount = totalCount };
        }
        public async Task<bool> SoftDeleteTaskAsync(int taskId, int userId, string role)
        {
            var task = await _context.Tasks.FindAsync(taskId);
            if (task == null) throw new Exception("Task not found");
            if (role == "Creator" && task.CreatorId != userId) throw new Exception("Access denied");
            if (role != "Creator" && role != "Admin") throw new Exception("Access denied");
            task.IsDeleted = true;
            task.DeletedAt = TimeHelper.Now;
            task.DeletedByUserId = userId;

            var lastLogTime3 = await _context.Logs.Where(l => l.TaskItemId == task.Id).OrderByDescending(l => l.UpdatedAt).Select(l => (DateTime?)l.UpdatedAt).FirstOrDefaultAsync() ?? task.CreatedAt;
            var log = new Log
            {
                TaskItemId = task.Id,
                ActionType = "TaskDeleted",
                PreviousStatus = task.Status,
                CurrentStatus = "Deleted",
                Comment = "Task soft-deleted",
                UpdatedByUserId = userId,
                UpdatedAt = TimeHelper.Now,
                TimeTakenHours = (int)Math.Round((TimeHelper.Now - lastLogTime3).TotalHours)
            };
            _context.Logs.Add(log);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
