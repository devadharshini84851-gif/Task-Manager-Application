using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Tasks;
using task_manager_api_backend.Extensions;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Hubs;
using task_manager_api_backend.Models;
using task_manager_api_backend.Services.Tasks;
using task_manger_api_backend.DTOs.Tasks;

namespace task_manager_api_backend.Controllers
{
    [ApiController]
    [Route("api/tasks")]
    [Authorize]
    public class TasksController : ControllerBase
    {
        private readonly ITaskService _taskService;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ApplicationDbContext _context;
        public TasksController(ITaskService taskService, IHubContext<NotificationHub> hubContext, ApplicationDbContext context)
        {
            _taskService = taskService;
            _hubContext = hubContext;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetTasks()
        {
            var userId = User.GetUserId();
            var role=User.GetUserRole();
            var tasks=await _taskService.GetTasksAsync(userId, role);
            return Ok(tasks);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetTaskById(int id)
        {
            var userId = User.GetUserId();
            var role = User.GetUserRole();
            var task = await _taskService.GetTaskByIdAsync(id, userId, role);
            if (task == null) return NotFound(new { message = "Task not found | Access Denied" });
            return Ok(task);
        }
        [Authorize(Roles ="Creator")]
        [HttpPost]
        public async Task<IActionResult> createTask([FromBody] CreateTaskDto request)
        {
            var creatorId = User.GetUserId();
            if (request.Deadline < TimeHelper.Now) return BadRequest(new { message = "Deadline cannot be in the past" });
            try
            {
                var taskId = await _taskService.CreateTaskAsync(request, creatorId);

                var creatorName = _context.Users.Where(u => u.Id == creatorId).Select(u => u.FullName).FirstOrDefault();

                var assigneeIds = _context.TaskAssignees.Where(ta => ta.TaskId == taskId).Select(ta => ta.UserId).ToList();
                foreach (var aid in assigneeIds)
                {
                    var notification = new Notification
                    {
                        UserId = aid,
                        Message = $"{creatorName} assigned you a new task: \"{request.Title}\"",
                        Type = "TaskCreated",
                        ReferenceId = taskId,
                        CreatedAt = TimeHelper.Now
                    };
                    _context.Notifications.Add(notification);
                    await _context.SaveChangesAsync();

                    await _hubContext.Clients.Group($"user_{aid}").SendAsync("ReceiveNotification", new
                    {
                        notification.Id,
                        notification.Message,
                        notification.Type,
                        notification.ReferenceId,
                        notification.IsRead,
                        notification.CreatedAt
                    });
                }

                await _hubContext.Clients.All.SendAsync("TaskDataChanged");

                return Ok(new
                {
                    message = "Task Created Successfully",
                    taskId = taskId
                });
            }
            catch(Exception ex) 
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPatch("{id:int}")]
        [Authorize]
        public async Task<IActionResult> UpdateTask(int id, [FromBody] UpdateTaskDto request)
        {
            var userId = User.GetUserId();
            var role = User.GetUserRole();
            try
            {
                await _taskService.UpdateTaskAsync(id, request, userId, role);

                var task = await _context.Tasks.Include(t => t.TaskAssignees).FirstOrDefaultAsync(t => t.Id == id);
                if (task != null)
                {
                    var updaterName = _context.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefault();
                    var allAssigneeIds = task.TaskAssignees.Select(ta => ta.UserId).ToList();
                    if (!allAssigneeIds.Contains(task.AssigneeId)) allAssigneeIds.Add(task.AssigneeId);

                    if (request.IsFreezeToggle == true)
                    {
                        var action = task.IsFrozen ? "froze" : "unfroze";
                        var freezeMsg = $"{updaterName} {action} task \"{task.Title}\": \"{request.Comment}\"";
                        foreach (var aid in allAssigneeIds.Where(x => x != userId))
                        {
                            var n = new Notification
                            {
                                UserId = aid,
                                Message = freezeMsg,
                                Type = task.IsFrozen ? "TaskFrozen" : "TaskUnfrozen",
                                ReferenceId = id,
                                CreatedAt = TimeHelper.Now
                            };
                            _context.Notifications.Add(n);
                            await _context.SaveChangesAsync();
                            await _hubContext.Clients.Group($"user_{aid}").SendAsync("ReceiveNotification", new
                            {
                                n.Id, n.Message, n.Type, n.ReferenceId, n.IsRead, n.CreatedAt
                            });
                        }
                        return Ok(new { message = $"Task {action} successfully" });
                    }

                    if (role == "Assignee")
                    {
                        string message = "";
                        if (request.Status != null)
                            message = $"{updaterName} updated task \"{task.Title}\" status to {request.Status}";
                        if (!string.IsNullOrEmpty(request.Comment))
                            message = $"{updaterName} commented on task \"{task.Title}\": \"{request.Comment}\"";
                        if (request.Status != null && !string.IsNullOrEmpty(request.Comment))
                            message = $"{updaterName} updated task \"{task.Title}\" to {request.Status} with comment: \"{request.Comment}\"";

                        if (!string.IsNullOrEmpty(message))
                        {
                            var notification = new Notification
                            {
                                UserId = task.CreatorId,
                                Message = message,
                                Type = "TaskUpdated",
                                ReferenceId = id,
                                CreatedAt = TimeHelper.Now
                            };
                            _context.Notifications.Add(notification);
                            await _context.SaveChangesAsync();
                            await _hubContext.Clients.Group($"user_{task.CreatorId}").SendAsync("ReceiveNotification", new
                            {
                                notification.Id, notification.Message, notification.Type,
                                notification.ReferenceId, notification.IsRead, notification.CreatedAt
                            });
                        }
                    }
                    else if (role == "Creator")
                    {
                        var msg = request.Status == "Approved"
                            ? $"{updaterName} approved your task \"{task.Title}\""
                            : $"{updaterName} updated your task \"{task.Title}\"";
                        foreach (var aid in allAssigneeIds.Where(x => x != userId))
                        {
                            var n = new Notification
                            {
                                UserId = aid,
                                Message = msg,
                                Type = "TaskUpdated",
                                ReferenceId = id,
                                CreatedAt = TimeHelper.Now
                            };
                            _context.Notifications.Add(n);
                            await _context.SaveChangesAsync();
                            await _hubContext.Clients.Group($"user_{aid}").SendAsync("ReceiveNotification", new
                            {
                                n.Id, n.Message, n.Type, n.ReferenceId, n.IsRead, n.CreatedAt
                            });
                        }
                    }
                    else if (role == "Admin")
                    {
                        var adminMsg = $"Admin {updaterName} updated task \"{task.Title}\"";
                        var notifyIds = new List<int> { task.CreatorId };
                        notifyIds.AddRange(allAssigneeIds);
                        notifyIds = notifyIds.Where(x => x != userId).Distinct().ToList();
                        foreach (var nid in notifyIds)
                        {
                            var n = new Notification
                            {
                                UserId = nid,
                                Message = adminMsg,
                                Type = "TaskUpdated",
                                ReferenceId = id,
                                CreatedAt = TimeHelper.Now
                            };
                            _context.Notifications.Add(n);
                            await _context.SaveChangesAsync();
                            await _hubContext.Clients.Group($"user_{nid}").SendAsync("ReceiveNotification", new
                            {
                                n.Id, n.Message, n.Type, n.ReferenceId, n.IsRead, n.CreatedAt
                            });
                        }
                    }
                }

                await _hubContext.Clients.All.SendAsync("TaskDataChanged");
                return Ok(new { message = "Task updated successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.InnerException?.Message??ex.Message });
            }
        }
        [HttpGet("{taskId:int}/logs")]
        [Authorize]
        public async Task<IActionResult> GetTasksLogs(int taskId)
        {
            var userId = User.GetUserId();
            var role = User.GetUserRole();
            try
            {
                var logs = await _taskService.GetTaskLogsAsync(taskId, userId, role);
                return Ok(logs);
            }
            catch (Exception ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
        }
        [HttpGet("summary")]
        [Authorize]
        public async Task<IActionResult> GetTaskSummary()
        {
            var userId=User.GetUserId();
            var role = User.GetUserRole();
            var summary = await _taskService.GetTaskSummaryAsync(userId, role);
            return Ok(summary);
            
        }

        [HttpGet("menu")]
        [Authorize]
        public async Task<IActionResult> GetTasksFilter([FromQuery] string? priority,[FromQuery] string? status,[FromQuery] string? search,[FromQuery] int page = 1,[FromQuery] int pageSize = 10,[FromQuery] string? sortColumn = null,[FromQuery] string? sortDirection = null,[FromQuery] DateTime? fromDate = null,[FromQuery] DateTime? toDate = null)
        {
            var userId= User.GetUserId();
            var role = User.GetUserRole();
            var filter = new TaskFilterDto
            {
                Priority = priority,
                Status = status,
                Search = search,
                Page = page,
                PageSize = pageSize,
                SortColumn = sortColumn,
                SortDirection = sortDirection,
                FromDate = fromDate,
                ToDate = toDate
            };
            var result=await _taskService.GetTasksFilterAsync(userId, role, filter);
            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Creator,Admin")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var userId = User.GetUserId();
            var role = User.GetUserRole();
            try
            {
                var task = await _context.Tasks.Include(t => t.TaskAssignees).FirstOrDefaultAsync(t => t.Id == id);
                if (task == null) return NotFound(new { message = "Task not found" });

                await _taskService.SoftDeleteTaskAsync(id, userId, role);

                var deleterName = _context.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefault();
                var targetUserIds = new List<int>();

                if (task.CreatorId != userId) targetUserIds.Add(task.CreatorId);
                foreach (var ta in task.TaskAssignees)
                {
                    if (ta.UserId != userId && !targetUserIds.Contains(ta.UserId))
                        targetUserIds.Add(ta.UserId);
                }
                if (task.AssigneeId != userId && !targetUserIds.Contains(task.AssigneeId))
                    targetUserIds.Add(task.AssigneeId);

                foreach (var targetId in targetUserIds)
                {
                    var notification = new Notification
                    {
                        UserId = targetId,
                        Message = $"{deleterName} deleted the task \"{task.Title}\"",
                        Type = "TaskDeleted",
                        ReferenceId = id,
                        CreatedAt = TimeHelper.Now
                    };
                    _context.Notifications.Add(notification);
                    await _context.SaveChangesAsync();

                    await _hubContext.Clients.Group($"user_{targetId}").SendAsync("ReceiveNotification", new
                    {
                        notification.Id,
                        notification.Message,
                        notification.Type,
                        notification.ReferenceId,
                        notification.IsRead,
                        notification.CreatedAt
                    });
                }

                await _hubContext.Clients.All.SendAsync("TaskDataChanged");
                return Ok(new { message = "Task deleted successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
