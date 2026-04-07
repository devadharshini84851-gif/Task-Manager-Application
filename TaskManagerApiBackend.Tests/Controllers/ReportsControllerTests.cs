using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Moq;
using task_manager_api_backend.Controllers;
using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Reports;
using task_manager_api_backend.Hubs;
using task_manager_api_backend.Services.Reports;
using TaskManagerApiBackend.Tests.Helpers;

namespace TaskManagerApiBackend.Tests.Controllers
{
    public class ReportsControllerTests
    {
        private readonly Mock<IReportService> _mockReportService;
        private readonly Mock<IHubContext<NotificationHub>> _mockHubContext;
        private readonly ReportsController _controller;

        public ReportsControllerTests()
        {
            _mockReportService = new Mock<IReportService>();
            _mockHubContext = new Mock<IHubContext<NotificationHub>>();

            var mockClients = new Mock<IHubClients>();
            var mockAll = new Mock<IClientProxy>();
            mockClients.Setup(c => c.All).Returns(mockAll.Object);
            _mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

            _controller = new ReportsController(_mockReportService.Object, _mockHubContext.Object);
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
        public async Task GetReports_ReturnsOk()
        {
            var paged = new PagedResult<ReportResponseDto> { Items = new List<ReportResponseDto>(), TotalCount = 0, Page = 1, PageSize = 4 };
            _mockReportService.Setup(s => s.GetReportsPagedAsync(1, 4)).ReturnsAsync(paged);

            var result = await _controller.GetReports(1, 4);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetReportById_ReturnsOk()
        {
            var report = new ReportResponseDto { Id = 1, Type = "Task", FilePath = "r.xlsx", GeneratedByUserName = "Admin" };
            _mockReportService.Setup(s => s.GetReportByIdAsync(1)).ReturnsAsync(report);

            var result = await _controller.GetReportById(1);

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(ok.Value);
        }

        [Fact]
        public async Task GetReportsSummary_ReturnsOk()
        {
            var summary = new ReportSummaryDto { TotalReports = 5, TotalTaskReports = 3, TotalUserReports = 2 };
            _mockReportService.Setup(s => s.GetReportSummaryAsync()).ReturnsAsync(summary);

            var result = await _controller.GetReportsSummary();

            var ok = Assert.IsType<OkObjectResult>(result);
            var data = Assert.IsType<ReportSummaryDto>(ok.Value);
            Assert.Equal(5, data.TotalReports);
        }

        [Fact]
        public async Task DownloadReport_ReturnsFile()
        {
            var fileBytes = new byte[] { 0x50, 0x4B };
            _mockReportService.Setup(s => s.GenerateExcelReportAsync(1, "Admin", It.IsAny<List<string>?>(), It.IsAny<List<string>?>(), It.IsAny<List<string>?>())).ReturnsAsync(fileBytes);
            _mockReportService.Setup(s => s.SaveReportRecordAsync(1, "Admin", It.IsAny<string>())).Returns(System.Threading.Tasks.Task.CompletedTask);

            var result = await _controller.DownloadReport(null, null, null);

            Assert.IsType<FileContentResult>(result);
        }

        [Fact]
        public async Task DownloadReport_WithColumns_ReturnsFile()
        {
            var fileBytes = new byte[] { 0x50, 0x4B };
            _mockReportService.Setup(s => s.GenerateExcelReportAsync(1, "Admin", It.IsAny<List<string>?>(), It.IsAny<List<string>?>(), It.IsAny<List<string>?>())).ReturnsAsync(fileBytes);
            _mockReportService.Setup(s => s.SaveReportRecordAsync(1, "Admin", It.IsAny<string>())).Returns(System.Threading.Tasks.Task.CompletedTask);

            var result = await _controller.DownloadReport("ID,Full Name", "ID,Title", "ID,Task ID");

            Assert.IsType<FileContentResult>(result);
        }

        [Fact]
        public async Task DownloadReport_ServiceThrows_Returns500()
        {
            _mockReportService.Setup(s => s.GenerateExcelReportAsync(1, "Admin", It.IsAny<List<string>?>(), It.IsAny<List<string>?>(), It.IsAny<List<string>?>())).ThrowsAsync(new Exception("Excel error"));

            var result = await _controller.DownloadReport(null, null, null);

            var statusResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, statusResult.StatusCode);
        }
    }
}
