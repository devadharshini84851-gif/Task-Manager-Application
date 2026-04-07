using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Tasks;
using task_manager_api_backend.Models;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Services.Tasks;
using task_manger_api_backend.DTOs.Tasks;
using TaskManagerApiBackend.Tests.Helpers;

namespace TaskManagerApiBackend.Tests.Services
{
    public class TaskServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly TaskService _taskService;

        public TaskServiceTests()
        {
            _context = TestDbContextFactory.Create(Guid.NewGuid().ToString());
            _taskService = new TaskService(_context);
        }

        public void Dispose() => _context.Dispose();

        private async Task<(User creator, User assignee)> SeedUsersAsync()
        {
            var creator = new User
            {
                FullName = "Creator One",
                Email = "creator@test.com",
                PasswordHash = "hash",
                Role = "Creator",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            var assignee = new User
            {
                FullName = "Assignee One",
                Email = "assignee@test.com",
                PasswordHash = "hash",
                Role = "Assignee",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.AddRange(creator, assignee);
            await _context.SaveChangesAsync();
            return (creator, assignee);
        }

        private async System.Threading.Tasks.Task<task_manager_api_backend.Models.Task> SeedTaskAsync(int creatorId, int assigneeId, string status = "ToDo", bool isDeleted = false)
        {
            var task = new task_manager_api_backend.Models.Task
            {
                Title = "Test Task",
                Description = "Test Description",
                CategoryTag = "Backend",
                Priority = "High",
                Status = status,
                Deadline = TimeHelper.Now.AddDays(7),
                CreatedAt = TimeHelper.Now,
                CreatorId = creatorId,
                AssigneeId = assigneeId,
                IsDeleted = isDeleted
            };
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            _context.TaskAssignees.Add(new TaskAssignee { TaskId = task.Id, UserId = assigneeId });
            await _context.SaveChangesAsync();

            return task;
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateTaskAsync_ValidRequest_ReturnsTaskId()
        {
            var (creator, assignee) = await SeedUsersAsync();

            var taskId = await _taskService.CreateTaskAsync(new CreateTaskDto
            {
                Title = "New Task",
                Description = "Desc",
                CategoryTag = "Frontend",
                Priority = "Medium",
                Deadline = TimeHelper.Now.AddDays(5),
                AssigneeId = assignee.Id
            }, creator.Id);

            Assert.True(taskId > 0);
            var created = await _context.Tasks.FindAsync(taskId);
            Assert.NotNull(created);
            Assert.Equal("New Task", created!.Title);
            Assert.Equal("ToDo", created.Status);
            Assert.Equal(creator.Id, created.CreatorId);
            Assert.Equal(assignee.Id, created.AssigneeId);
            Assert.False(created.IsDeleted);
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateTaskAsync_InvalidAssignee_ThrowsException()
        {
            var (creator, _) = await SeedUsersAsync();

            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.CreateTaskAsync(new CreateTaskDto
                {
                    Title = "Task",
                    Description = "Desc",
                    CategoryTag = "Tag",
                    Priority = "Low",
                    Deadline = TimeHelper.Now.AddDays(5),
                    AssigneeId = 9999
                }, creator.Id)
            );
            Assert.Contains("Invalid or Inactive Assignee", ex.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateTaskAsync_InactiveAssignee_ThrowsException()
        {
            var (creator, assignee) = await SeedUsersAsync();
            assignee.IsActive = false;
            await _context.SaveChangesAsync();

            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.CreateTaskAsync(new CreateTaskDto
                {
                    Title = "Task",
                    Description = "Desc",
                    CategoryTag = "Tag",
                    Priority = "Low",
                    Deadline = TimeHelper.Now.AddDays(5),
                    AssigneeId = assignee.Id
                }, creator.Id)
            );
            Assert.Contains("Invalid or Inactive Assignee", ex.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateTaskAsync_MultipleAssignees_CreatesTaskAssignees()
        {
            var (creator, assignee1) = await SeedUsersAsync();
            var assignee2 = new User
            {
                FullName = "Assignee Two",
                Email = "assignee2@test.com",
                PasswordHash = "hash",
                Role = "Assignee",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(assignee2);
            await _context.SaveChangesAsync();

            var taskId = await _taskService.CreateTaskAsync(new CreateTaskDto
            {
                Title = "Multi Task",
                Description = "Desc",
                CategoryTag = "Tag",
                Priority = "High",
                Deadline = TimeHelper.Now.AddDays(5),
                AssigneeId = assignee1.Id,
                AssigneeIds = new List<int> { assignee1.Id, assignee2.Id }
            }, creator.Id);

            var tas = _context.TaskAssignees.Where(ta => ta.TaskId == taskId).ToList();
            Assert.Equal(2, tas.Count);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateTaskAsync_CreatorUpdatesTitle_Succeeds()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            var result = await _taskService.UpdateTaskAsync(task.Id, new UpdateTaskDto
            {
                Title = "Updated Title",
                Comment = "Changed title"
            }, creator.Id, "Creator");

            Assert.True(result);
            var updated = await _context.Tasks.FindAsync(task.Id);
            Assert.Equal("Updated Title", updated!.Title);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateTaskAsync_AssigneeChangesStatus_CreatesLog()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            await _taskService.UpdateTaskAsync(task.Id, new UpdateTaskDto
            {
                Status = "InProgress",
                Comment = "Starting work"
            }, assignee.Id, "Assignee");

            var updated = await _context.Tasks.FindAsync(task.Id);
            Assert.Equal("InProgress", updated!.Status);

            var log = _context.Logs.FirstOrDefault(l => l.TaskItemId == task.Id);
            Assert.NotNull(log);
            Assert.Equal("StatusChanged", log!.ActionType);
            Assert.Equal("ToDo", log.PreviousStatus);
            Assert.Equal("InProgress", log.CurrentStatus);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateTaskAsync_AssigneeWithNoStatus_ThrowsException()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.UpdateTaskAsync(task.Id, new UpdateTaskDto
                {
                    Comment = "No status"
                }, assignee.Id, "Assignee")
            );
            Assert.Contains("Status required", ex.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateTaskAsync_CreatorAccessDenied_ThrowsException()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var otherCreator = new User
            {
                FullName = "Other Creator",
                Email = "other@test.com",
                PasswordHash = "hash",
                Role = "Creator",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(otherCreator);
            await _context.SaveChangesAsync();

            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.UpdateTaskAsync(task.Id, new UpdateTaskDto
                {
                    Title = "Hack"
                }, otherCreator.Id, "Creator")
            );
            Assert.Contains("Access denied", ex.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateTaskAsync_NonExistentTask_ThrowsException()
        {
            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.UpdateTaskAsync(9999, new UpdateTaskDto { Status = "Done" }, 1, "Admin")
            );
            Assert.Contains("Task not found", ex.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateTaskAsync_IssueRaised_SetsCorrectActionType()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var task = await SeedTaskAsync(creator.Id, assignee.Id, "InProgress");

            await _taskService.UpdateTaskAsync(task.Id, new UpdateTaskDto
            {
                Status = "InProgress",
                Comment = "Blocked by dependency",
                IsIssueRaised = true
            }, assignee.Id, "Assignee");

            var log = _context.Logs.FirstOrDefault(l => l.TaskItemId == task.Id);
            Assert.NotNull(log);
            Assert.Equal("IssueRaised", log!.ActionType);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateTaskAsync_FreezeToggle_FreezesTask()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            await _taskService.UpdateTaskAsync(task.Id, new UpdateTaskDto
            {
                IsFreezeToggle = true,
                Comment = "Freezing task"
            }, creator.Id, "Creator");

            var updated = await _context.Tasks.FindAsync(task.Id);
            Assert.True(updated!.IsFrozen);

            var log = _context.Logs.FirstOrDefault(l => l.TaskItemId == task.Id);
            Assert.Equal("TaskFrozen", log!.ActionType);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateTaskAsync_AssigneeOnFrozenTask_ThrowsException()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var task = await SeedTaskAsync(creator.Id, assignee.Id);
            task.IsFrozen = true;
            await _context.SaveChangesAsync();

            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.UpdateTaskAsync(task.Id, new UpdateTaskDto
                {
                    Status = "InProgress"
                }, assignee.Id, "Assignee")
            );
            Assert.Contains("frozen", ex.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task SoftDeleteTaskAsync_CreatorDeletes_SetsIsDeleted()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            var result = await _taskService.SoftDeleteTaskAsync(task.Id, creator.Id, "Creator");

            Assert.True(result);
            var deleted = await _context.Tasks.FindAsync(task.Id);
            Assert.True(deleted!.IsDeleted);
            Assert.NotNull(deleted.DeletedAt);
            Assert.Equal(creator.Id, deleted.DeletedByUserId);

            var log = _context.Logs.FirstOrDefault(l => l.TaskItemId == task.Id && l.ActionType == "TaskDeleted");
            Assert.NotNull(log);
        }

        [Fact]
        public async System.Threading.Tasks.Task SoftDeleteTaskAsync_WrongCreator_ThrowsAccessDenied()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var otherCreator = new User
            {
                FullName = "Other",
                Email = "other@t.com",
                PasswordHash = "h",
                Role = "Creator",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(otherCreator);
            await _context.SaveChangesAsync();

            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.SoftDeleteTaskAsync(task.Id, otherCreator.Id, "Creator")
            );
            Assert.Contains("Access denied", ex.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task SoftDeleteTaskAsync_AssigneeRole_ThrowsAccessDenied()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.SoftDeleteTaskAsync(task.Id, assignee.Id, "Assignee")
            );
            Assert.Contains("Access denied", ex.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task SoftDeleteTaskAsync_AdminDeletes_Succeeds()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var admin = new User
            {
                FullName = "Admin",
                Email = "admin@t.com",
                PasswordHash = "h",
                Role = "Admin",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(admin);
            await _context.SaveChangesAsync();

            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            var result = await _taskService.SoftDeleteTaskAsync(task.Id, admin.Id, "Admin");
            Assert.True(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task SoftDeleteTaskAsync_NonExistentTask_ThrowsException()
        {
            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.SoftDeleteTaskAsync(9999, 1, "Admin")
            );
            Assert.Contains("Task not found", ex.Message);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetTaskLogsAsync_CreatorViewsOwnTaskLogs_Succeeds()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            _context.Logs.Add(new Log
            {
                TaskItemId = task.Id,
                ActionType = "TaskCreated",
                PreviousStatus = "None",
                CurrentStatus = "ToDo",
                Comment = "Task created",
                UpdatedByUserId = creator.Id,
                UpdatedAt = TimeHelper.Now
            });
            await _context.SaveChangesAsync();

            var logs = await _taskService.GetTaskLogsAsync(task.Id, creator.Id, "Creator");

            Assert.Single(logs);
            Assert.Equal("TaskCreated", logs[0].ActionType);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetTaskLogsAsync_CreatorViewsOtherTask_ThrowsAccessDenied()
        {
            var (creator, assignee) = await SeedUsersAsync();
            var otherCreator = new User
            {
                FullName = "Other",
                Email = "other@t.com",
                PasswordHash = "h",
                Role = "Creator",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(otherCreator);
            await _context.SaveChangesAsync();

            var task = await SeedTaskAsync(creator.Id, assignee.Id);

            var ex = await Assert.ThrowsAsync<Exception>(() =>
                _taskService.GetTaskLogsAsync(task.Id, otherCreator.Id, "Creator")
            );
            Assert.Contains("Access Denied", ex.Message);
        }
    }
}
