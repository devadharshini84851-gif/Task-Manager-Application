using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Moq;
using task_manager_api_backend.Controllers;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Tasks;
using task_manager_api_backend.DTOs.Logs;
using task_manager_api_backend.Hubs;
using task_manager_api_backend.Models;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Services.Tasks;
using task_manger_api_backend.DTOs.Tasks;
using TaskManagerApiBackend.Tests.Helpers;

namespace TaskManagerApiBackend.Tests.Controllers
{
    public class TasksControllerTests : IDisposable
    {
        private readonly Mock<ITaskService> _mockTaskService;
        private readonly Mock<IHubContext<NotificationHub>> _mockHubContext;
        private readonly ApplicationDbContext _context;
        private readonly TasksController _controller;

        public TasksControllerTests()
        {
            _mockTaskService = new Mock<ITaskService>();
            _mockHubContext = new Mock<IHubContext<NotificationHub>>();
            _context = TestDbContextFactory.Create(Guid.NewGuid().ToString());

            var mockClients = new Mock<IHubClients>();
            var mockAll = new Mock<IClientProxy>();
            var mockGroup = new Mock<IClientProxy>();
            mockClients.Setup(c => c.All).Returns(mockAll.Object);
            mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockGroup.Object);
            _mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

            _controller = new TasksController(_mockTaskService.Object, _mockHubContext.Object, _context);
            SetUser(1, "Creator");
        }

        public void Dispose() => _context.Dispose();

        private void SetUser(int userId, string role)
        {
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = ClaimsPrincipalHelper.Create(userId, role)
                }
            };
        }

        private async System.Threading.Tasks.Task<User> SeedCreatorAndAssignee()
        {
            var creator = new User { Id = 1, FullName = "Creator", Email = "c@t.com", PasswordHash = "h", Role = "Creator", IsActive = true, CreatedAt = TimeHelper.Now };
            var assignee = new User { Id = 2, FullName = "Assignee", Email = "a@t.com", PasswordHash = "h", Role = "Assignee", IsActive = true, CreatedAt = TimeHelper.Now };
            _context.Users.AddRange(creator, assignee);
            await _context.SaveChangesAsync();
            return creator;
        }

        [Fact]
        public async System.Threading.Tasks.Task GetTasks_ReturnsOkWithTasks()
        {
            var tasks = new List<TaskDto>
            {
                new TaskDto { Id = 1, Title = "Task 1", Status = "ToDo", Priority = "High" }
            };
            _mockTaskService.Setup(s => s.GetTasksAsync(1, "Creator")).ReturnsAsync(tasks);

            var result = await _controller.GetTasks();

            var ok = Assert.IsType<OkObjectResult>(result);
            var data = Assert.IsType<List<TaskDto>>(ok.Value);
            Assert.Single(data);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetTaskById_ExistingTask_ReturnsOk()
        {
            var task = new TaskDto { Id = 1, Title = "Task 1", Status = "ToDo", Priority = "High" };
            _mockTaskService.Setup(s => s.GetTaskByIdAsync(1, 1, "Creator")).ReturnsAsync(task);

            var result = await _controller.GetTaskById(1);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetTaskById_NotFound_ReturnsNotFound()
        {
            _mockTaskService.Setup(s => s.GetTaskByIdAsync(999, 1, "Creator")).ReturnsAsync((TaskDto?)null);

            var result = await _controller.GetTaskById(999);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateTask_ValidRequest_ReturnsOk()
        {
            await SeedCreatorAndAssignee();
            var request = new CreateTaskDto
            {
                Title = "New Task",
                Description = "Desc",
                CategoryTag = "Bug",
                Priority = "High",
                Deadline = TimeHelper.Now.AddDays(7),
                AssigneeId = 2
            };
            _mockTaskService.Setup(s => s.CreateTaskAsync(request, 1)).ReturnsAsync(1);

            var result = await _controller.createTask(request);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateTask_PastDeadline_ReturnsBadRequest()
        {
            var request = new CreateTaskDto
            {
                Title = "Bad Task",
                Description = "D",
                CategoryTag = "Cat",
                Priority = "Low",
                Deadline = TimeHelper.Now.AddDays(-1),
                AssigneeId = 2
            };

            var result = await _controller.createTask(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateTask_ServiceThrows_ReturnsBadRequest()
        {
            var request = new CreateTaskDto
            {
                Title = "Task",
                Description = "D",
                CategoryTag = "Cat",
                Priority = "High",
                Deadline = TimeHelper.Now.AddDays(7),
                AssigneeId = 999
            };
            _mockTaskService.Setup(s => s.CreateTaskAsync(request, 1)).ThrowsAsync(new Exception("Assignee not found"));

            var result = await _controller.createTask(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetTasksLogs_ReturnsOk()
        {
            var logs = new List<LogResponseDto>();
            _mockTaskService.Setup(s => s.GetTaskLogsAsync(1, 1, "Creator")).ReturnsAsync(logs);

            var result = await _controller.GetTasksLogs(1);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetTasksLogs_AccessDenied_Returns403()
        {
            _mockTaskService.Setup(s => s.GetTaskLogsAsync(1, 1, "Creator")).ThrowsAsync(new Exception("Access denied"));

            var result = await _controller.GetTasksLogs(1);

            var statusResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(403, statusResult.StatusCode);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetTaskSummary_ReturnsOk()
        {
            var summary = new TaskSummaryDto { TotalTasks = 5, Role = "Creator" };
            _mockTaskService.Setup(s => s.GetTaskSummaryAsync(1, "Creator")).ReturnsAsync(summary);

            var result = await _controller.GetTaskSummary();

            var ok = Assert.IsType<OkObjectResult>(result);
            var data = Assert.IsType<TaskSummaryDto>(ok.Value);
            Assert.Equal(5, data.TotalTasks);
        }
    }
}
