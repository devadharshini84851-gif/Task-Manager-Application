using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Users;
using task_manager_api_backend.Extensions;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Hubs;
using task_manager_api_backend.Models;
using task_manager_api_backend.Services.Reports;
using task_manager_api_backend.Services.Users;

namespace task_manager_api_backend.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IUserService _userService;
        private readonly IHubContext<NotificationHub> _hubContext;
        public UsersController(ApplicationDbContext context, IUserService userService, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _userService = userService;
            _hubContext = hubContext;
        }
        
        
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await _context.Users
                .Select(u => new UserResponseDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email=u.Email,
                    Role=u.Role,
                    IsActive=u.IsActive,
                    FirstTimeLogin=u.FirstTimeLogin,
                    CreatedAt=u.CreatedAt

                }).ToListAsync();
            return Ok(users);
        }

        [HttpGet("mentionable")]
        public async Task<IActionResult> GetMentionableUsers()
        {
            var users = await _context.Users
                .Where(u => u.IsActive)
                .Select(u => new { u.Id, u.FullName })
                .ToListAsync();
            return Ok(users);
        }

        [Authorize(Roles = "Creator")]
        [HttpGet("assignees")]
        public async Task<IActionResult> GetAssignees()
        {
            var assignees = await _context.Users
                .Where(u => u.Role == "Assignee" && u.IsActive)
                .Select(u => new UserResponseDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    FirstTimeLogin = u.FirstTimeLogin,
                    CreatedAt = u.CreatedAt
                }).ToListAsync();
            return Ok(assignees);
        }
        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetUserById(int id)
        {
            var currentUserId = User.GetUserId();
            var currentUserRole = User.GetUserRole();
            if (currentUserRole != "Admin" && currentUserId != id) return StatusCode(403,new { message = "You are not allowed to acces this user's data" });
            var user = await _context.Users
                .Where(u => u.Id == id)
                .Select(u => new UserResponseDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    FirstTimeLogin = u.FirstTimeLogin,
                    CreatedAt = u.CreatedAt

                }).FirstOrDefaultAsync();
            if (user == null) return NotFound("User not found");
            return Ok(user);
        }
        [Authorize(Roles ="Admin")]
        [HttpPost]
        public async Task<IActionResult> CreateUser(CreateUserDto request)
        {
            var exists=await _context.Users.AnyAsync(u=>u.Email==request.Email);
            if (exists) return BadRequest(new { message = "Email Already Exists" });
            var hashedPassword=BCrypt.Net.BCrypt.HashPassword(request.Password);
            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                PasswordHash = hashedPassword,
                Role = request.Role,
                IsActive = true,
                FirstTimeLogin=true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var adminName = _context.Users.Where(u => u.Id == User.GetUserId()).Select(u => u.FullName).FirstOrDefault();
            var notification = new Notification
            {
                UserId = user.Id,
                Message = $"Welcome! Admin {adminName} added you to Task Manager.",
                Type = "UserCreated",
                ReferenceId = user.Id,
                CreatedAt = TimeHelper.Now
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            await _hubContext.Clients.Group($"user_{user.Id}").SendAsync("ReceiveNotification", new
            {
                notification.Id,
                notification.Message,
                notification.Type,
                notification.ReferenceId,
                notification.IsRead,
                notification.CreatedAt
            });

            await _hubContext.Clients.All.SendAsync("UserDataChanged");

            return Ok(new
            {
                message="User Created Successfully",
                userId=user.Id
            });
        }

        [Authorize]
        [HttpPatch("{id:int}")]
        public async Task<IActionResult> UpdateUser(int id,UpdateUserDto request)
        {
            var currentUserId = User.GetUserId();
            var currentUserRole = User.GetUserRole();
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "User not found" });
            if (currentUserRole != "Admin" && currentUserId != id) return StatusCode(403, new { message = "Access Denied" });
            if (request.FullName != null) user.FullName = request.FullName;
            if (request.IsActive.HasValue)
            {
                if (currentUserId == id && request.IsActive == false) return BadRequest(new { message = "You cannot deactivate yourself" });
                user.IsActive = request.IsActive.Value;
            }
            await _context.SaveChangesAsync();
            await _hubContext.Clients.All.SendAsync("UserDataChanged");
            return Ok(new { message = "User Updated Successfully" });
        }

        [Authorize]
        [HttpGet("{id:int}/stats")]
        public async Task<IActionResult> GetUserStats(int id)
        {
            var currentUserId = User.GetUserId();
            var currentUserRole = User.GetUserRole();
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "User not found" });
            if (currentUserRole != "Admin" && currentUserId != id) return StatusCode(403, new { message = "Access Denied" });
            if (user.Role == "Admin") return BadRequest(new { message = "Stats not applicable for admin" });

            var totalLogs = await _context.Logs.CountAsync(l=>l.UpdatedByUserId==id);
            int totalTasks = 0, todo = 0, inprogress = 0, done = 0, approved = 0;
            if (user.Role == "Creator")
            {
                var tasks = await _context.Tasks.Where(t => t.CreatorId == id).ToListAsync();
                totalTasks = tasks.Count;
                todo = tasks.Count(t => t.Status == "ToDo");
                inprogress= tasks.Count(t => t.Status == "InProgress");
                done= tasks.Count(t => t.Status == "Done");
                approved= tasks.Count(t => t.Status == "Approved");
            }else if (user.Role == "Assignee")
            {
                var tasks = await _context.Tasks.Where(t => t.AssigneeId == id).ToListAsync();
                totalTasks = tasks.Count;
                todo = tasks.Count(t => t.Status == "ToDo");
                inprogress = tasks.Count(t => t.Status == "InProgress");
                done = tasks.Count(t => t.Status == "Done");
                approved = tasks.Count(t => t.Status == "Approved");
            }
            var result = new UserStatsDto
            {
                TotalLogs = totalLogs,
                TotalTasks = totalTasks,
                ToDoCount = todo,
                InProgressCount = inprogress,
                DoneCount = done,
                ApprovedCount = approved,
                Role = user.Role
            };
            return Ok(result);
        }

        [Authorize(Roles ="Admin")]
        [HttpGet("summary")]
        public async Task<IActionResult> GetUserSummary()
        {

            var adminCount = await _context.Users.CountAsync(u => u.Role == "Admin");
            var creatorCount = await _context.Users.CountAsync(u => u.Role == "Creator");
            var assigneeCount = await _context.Users.CountAsync(u => u.Role == "Assignee");

            var activeCount = await _context.Users.CountAsync(u => u.IsActive);
            var inactiveCount = await _context.Users.CountAsync(u => !u.IsActive);

            var firstTimeTrue= await _context.Users.CountAsync(u => u.FirstTimeLogin);
            var firstTimeFalse = await _context.Users.CountAsync(u => !u.FirstTimeLogin);

            var users = await _context.Users.Select(u => new UserExperienceDto
            {
                UserId = u.Id,
                ExperienceInDays = EF.Functions.DateDiffDay(u.CreatedAt, TimeHelper.Now)
            }).ToListAsync();

            var result = new UserSummaryDto
            {
                AdminCount = adminCount,
                CreatorCount = creatorCount,
                AssigneeCount = assigneeCount,
                ActiveCount = activeCount,
                InactiveCount = inactiveCount,
                FirstTimeLoginTrueCount = firstTimeTrue,
                FirstTimeLoginFalseCount = firstTimeFalse,
                Experiences = users
            };
            return Ok(result);

        }

        
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var currentUserId = User.GetUserId();
            if (currentUserId == id) return BadRequest(new { message = "You cannot delete yourself" });

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "User not found" });

            var hasActiveTasks = await _context.Tasks.AnyAsync(t => !t.IsDeleted && (t.CreatorId == id || t.AssigneeId == id));
            if (hasActiveTasks) return BadRequest(new { message = "Cannot delete user with active tasks. Delete or reassign tasks first." });

            var userReports = await _context.Reports.Where(r => r.GeneratedByUserId == id).ToListAsync();
            _context.Reports.RemoveRange(userReports);

            var userLogs = await _context.Logs.Where(l => l.UpdatedByUserId == id).ToListAsync();
            _context.Logs.RemoveRange(userLogs);

            var softDeletedByUser = await _context.Tasks.Where(t => t.DeletedByUserId == id).ToListAsync();
            foreach (var t in softDeletedByUser) t.DeletedByUserId = null;

            var softDeletedTaskIds = await _context.Tasks
                .Where(t => t.IsDeleted && (t.CreatorId == id || t.AssigneeId == id))
                .Select(t => t.Id)
                .ToListAsync();

            if (softDeletedTaskIds.Count > 0)
            {
                var taskLogs = await _context.Logs.Where(l => softDeletedTaskIds.Contains(l.TaskItemId)).ToListAsync();
                _context.Logs.RemoveRange(taskLogs);

                var taskAssigneesForTasks = await _context.TaskAssignees.Where(ta => softDeletedTaskIds.Contains(ta.TaskId)).ToListAsync();
                _context.TaskAssignees.RemoveRange(taskAssigneesForTasks);

                var softDeletedTasks = await _context.Tasks.Where(t => softDeletedTaskIds.Contains(t.Id)).ToListAsync();
                _context.Tasks.RemoveRange(softDeletedTasks);
            }

            var taskAssignees = await _context.TaskAssignees.Where(ta => ta.UserId == id).ToListAsync();
            _context.TaskAssignees.RemoveRange(taskAssignees);

            var notifications = await _context.Notifications.Where(n => n.UserId == id).ToListAsync();
            _context.Notifications.RemoveRange(notifications);

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            await _hubContext.Clients.All.SendAsync("UserDataChanged");
            return Ok(new { message = "User deleted successfully" });
        }

        [HttpGet("menu")]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> GetUsersAsync([FromQuery] string? role, [FromQuery] bool? isActive, [FromQuery] bool? isFirstTimeLogin, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] string? sortColumn = null, [FromQuery] string? sortDirection = null)
        {
            var filter = new UserFilterDto
            {
                Role = role,
                IsActive = isActive,
                IsFirstTimeLogin = isFirstTimeLogin,
                Search = search,
                Page = page,
                PageSize = pageSize,
                SortColumn = sortColumn,
                SortDirection = sortDirection
            };
            var result = await _userService.GetUsersFilterAsync(filter);
            return Ok(result);
        }




    }
}
