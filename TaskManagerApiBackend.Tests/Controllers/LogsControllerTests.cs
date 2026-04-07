using task_manager_api_backend.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using task_manager_api_backend.Controllers;
using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Logs;
using task_manger_api_backend.DTOs.Logs;
using task_manger_api_backend.Services.Logs;
using TaskManagerApiBackend.Tests.Helpers;

namespace TaskManagerApiBackend.Tests.Controllers
{
    public class LogsControllerTests
    {
        private readonly Mock<ILogService> _mockLogService;
        private readonly LogsController _controller;

        public LogsControllerTests()
        {
            _mockLogService = new Mock<ILogService>();
            _controller = new LogsController(_mockLogService.Object);
            SetUser(1, "Admin");
        }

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

        [Fact]
        public async Task GetLogs_ReturnsOkWithLogs()
        {
            var logs = new List<LogResponseDto>
            {
                new LogResponseDto { Id = 1, TaskItemId = 1, ActionType = "Create", CurrentStatus = "ToDo", UpdatedByUserId = 1, UpdatedAt = TimeHelper.Now }
            };
            _mockLogService.Setup(s => s.GetLogsAsync(1, "Admin")).ReturnsAsync(logs);

            var result = await _controller.GetLogs();

            var ok = Assert.IsType<OkObjectResult>(result);
            var data = Assert.IsType<List<LogResponseDto>>(ok.Value);
            Assert.Single(data);
        }

        [Fact]
        public async Task GetLogById_ExistingLog_ReturnsOk()
        {
            var log = new LogResponseDto { Id = 1, TaskItemId = 1, ActionType = "Create", CurrentStatus = "ToDo", UpdatedByUserId = 1, UpdatedAt = TimeHelper.Now };
            _mockLogService.Setup(s => s.GetLogByIdAsync(1, 1, "Admin")).ReturnsAsync(log);

            var result = await _controller.GetLogById(1);

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(ok.Value);
        }

        [Fact]
        public async Task GetLogById_NotFound_ReturnsNotFound()
        {
            _mockLogService.Setup(s => s.GetLogByIdAsync(999, 1, "Admin")).ReturnsAsync((LogResponseDto?)null);

            var result = await _controller.GetLogById(999);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetUserLogs_ReturnsOk()
        {
            var logs = new List<LogResponseDto>();
            _mockLogService.Setup(s => s.GetLogsByUserAsync(5)).ReturnsAsync(logs);

            var result = await _controller.GetUserLogs(5);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetLogSummary_ReturnsOk()
        {
            var summary = new LogSummaryDto { TotalLogs = 10 };
            _mockLogService.Setup(s => s.GetLogSummaryAsync(1, "Admin")).ReturnsAsync(summary);

            var result = await _controller.GetLogSummary();

            var ok = Assert.IsType<OkObjectResult>(result);
            var data = Assert.IsType<LogSummaryDto>(ok.Value);
            Assert.Equal(10, data.TotalLogs);
        }

        [Fact]
        public async Task GetLogsFilter_ReturnsOk()
        {
            var paged = new PagedResult<LogResponseDto> { Items = new List<LogResponseDto>(), TotalCount = 0, Page = 1, PageSize = 10 };
            _mockLogService.Setup(s => s.GetLogsFilterAsync(1, "Admin", It.IsAny<LogFilterDto>())).ReturnsAsync(paged);

            var result = await _controller.GetLogsFilter("Create", null, null, null, 1, 10);

            Assert.IsType<OkObjectResult>(result);
        }
    }
}
