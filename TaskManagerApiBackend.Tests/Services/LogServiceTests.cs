using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Logs;
using task_manager_api_backend.Models;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Services.Logs;
using task_manger_api_backend.DTOs.Logs;
using TaskManagerApiBackend.Tests.Helpers;

namespace TaskManagerApiBackend.Tests.Services
{
    public class LogServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly LogService _logService;

        public LogServiceTests()
        {
            _context = TestDbContextFactory.Create(Guid.NewGuid().ToString());
            _logService = new LogService(_context);
        }

        public void Dispose() => _context.Dispose();

        private async System.Threading.Tasks.Task<(User creator, User assignee, task_manager_api_backend.Models.Task task)> SeedDataAsync()
        {
            var creator = new User
            {
                FullName = "Creator",
                Email = "creator@test.com",
                PasswordHash = "hash",
                Role = "Creator",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            var assignee = new User
            {
                FullName = "Assignee",
                Email = "assignee@test.com",
                PasswordHash = "hash",
                Role = "Assignee",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.AddRange(creator, assignee);
            await _context.SaveChangesAsync();

            var task = new task_manager_api_backend.Models.Task
            {
                Title = "Task 1",
                Description = "Desc",
                CategoryTag = "Backend",
                Priority = "High",
                Status = "InProgress",
                Deadline = TimeHelper.Now.AddDays(5),
                CreatedAt = TimeHelper.Now,
                CreatorId = creator.Id,
                AssigneeId = assignee.Id
            };
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            var logs = new List<Log>
            {
                new Log
                {
                    TaskItemId = task.Id,
                    ActionType = "TaskCreated",
                    PreviousStatus = "None",
                    CurrentStatus = "ToDo",
                    Comment = "Task created",
                    UpdatedByUserId = creator.Id,
                    UpdatedAt = TimeHelper.Now.AddHours(-2)
                },
                new Log
                {
                    TaskItemId = task.Id,
                    ActionType = "StatusChanged",
                    PreviousStatus = "ToDo",
                    CurrentStatus = "InProgress",
                    Comment = "Started work",
                    UpdatedByUserId = assignee.Id,
                    UpdatedAt = TimeHelper.Now.AddHours(-1)
                }
            };
            _context.Logs.AddRange(logs);
            await _context.SaveChangesAsync();

            return (creator, assignee, task);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogsAsync_AdminRole_ReturnsAllLogs()
        {
            var (creator, assignee, task) = await SeedDataAsync();
            var admin = new User
            {
                FullName = "Admin",
                Email = "admin@test.com",
                PasswordHash = "hash",
                Role = "Admin",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(admin);
            await _context.SaveChangesAsync();

            var logs = await _logService.GetLogsAsync(admin.Id, "Admin");

            Assert.Equal(2, logs.Count);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogsAsync_CreatorRole_ReturnsLogsForOwnTasks()
        {
            var (creator, assignee, task) = await SeedDataAsync();

            var logs = await _logService.GetLogsAsync(creator.Id, "Creator");

            Assert.Equal(2, logs.Count);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogsAsync_AssigneeRole_ReturnsOnlyOwnLogs()
        {
            var (creator, assignee, task) = await SeedDataAsync();

            var logs = await _logService.GetLogsAsync(assignee.Id, "Assignee");

            Assert.Single(logs);
            Assert.Equal("StatusChanged", logs[0].ActionType);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogByIdAsync_CreatorViewsOwnTaskLog_ReturnsLog()
        {
            var (creator, _, task) = await SeedDataAsync();
            var logId = _context.Logs.First(l => l.TaskItemId == task.Id).Id;

            var log = await _logService.GetLogByIdAsync(logId, creator.Id, "Creator");

            Assert.NotNull(log);
            Assert.Equal(logId, log!.Id);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogByIdAsync_AssigneeViewsUnownedLog_ReturnsNull()
        {
            var (creator, assignee, task) = await SeedDataAsync();
            var creatorLog = _context.Logs.First(l => l.UpdatedByUserId == creator.Id);

            var log = await _logService.GetLogByIdAsync(creatorLog.Id, assignee.Id, "Assignee");

            Assert.Null(log);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogSummaryAsync_ReturnsSummaryWithCorrectCounts()
        {
            var (creator, _, _) = await SeedDataAsync();

            var summary = await _logService.GetLogSummaryAsync(creator.Id, "Creator");

            Assert.Equal(2, summary.TotalLogs);
            Assert.Equal(1, summary.CreatedToToDoCount);
            Assert.Equal(1, summary.ToDoToInProgressCount);
            Assert.Equal(0, summary.InProgressToDoneCount);
            Assert.Equal(0, summary.DoneToApprovedCount);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogsFilterAsync_FilterByActionType_FiltersCorrectly()
        {
            var (creator, _, _) = await SeedDataAsync();

            var result = await _logService.GetLogsFilterAsync(creator.Id, "Creator", new LogFilterDto
            {
                ActionType = "StatusChanged"
            });

            Assert.Single(result.Items);
            Assert.Equal("StatusChanged", result.Items[0].ActionType);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogsFilterAsync_FilterByCurrentStatus_FiltersCorrectly()
        {
            var (creator, _, _) = await SeedDataAsync();

            var result = await _logService.GetLogsFilterAsync(creator.Id, "Creator", new LogFilterDto
            {
                CurrentStatus = "ToDo"
            });

            Assert.Single(result.Items);
            Assert.Equal("ToDo", result.Items[0].CurrentStatus);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogsFilterAsync_SearchByComment_FiltersCorrectly()
        {
            var (creator, _, _) = await SeedDataAsync();

            var result = await _logService.GetLogsFilterAsync(creator.Id, "Creator", new LogFilterDto
            {
                Search = "started"
            });

            Assert.Single(result.Items);
            Assert.Contains("Started", result.Items[0].Comment);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetLogsFilterAsync_Pagination_ReturnsCorrectPage()
        {
            var (creator, _, _) = await SeedDataAsync();

            var result = await _logService.GetLogsFilterAsync(creator.Id, "Creator", new LogFilterDto
            {
                Page = 1,
                PageSize = 1
            });

            Assert.Single(result.Items);
            Assert.Equal(2, result.TotalCount);
            Assert.Equal(1, result.Page);
        }
    }
}
