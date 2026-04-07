using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using task_manager_api_backend.Extensions;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Hubs;
using task_manager_api_backend.Services.Reports;

namespace task_manager_api_backend.Controllers
{
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _reportService;
        private readonly IHubContext<NotificationHub> _hubContext;
        public ReportsController(IReportService reportService, IHubContext<NotificationHub> hubContext)
        {
            _reportService = reportService;
            _hubContext = hubContext;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetReports([FromQuery] int page = 1, [FromQuery] int pageSize = 4)
        {
            var result = await _reportService.GetReportsPagedAsync(page, pageSize);
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetReportById(int reportId)
        {
            var report=await _reportService.GetReportByIdAsync(reportId);
            return Ok(report);
        }

        [HttpGet("summary")]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> GetReportsSummary()
        {
            var summary=await _reportService.GetReportSummaryAsync();
            return Ok(summary);
        }

        [HttpGet("download")]
        [Authorize]
        public async Task<IActionResult> DownloadReport(
            [FromQuery] string? userColumns = null,
            [FromQuery] string? taskColumns = null,
            [FromQuery] string? logColumns = null)
        {
            try
            {
                var userId = User.GetUserId();
                var role = User.GetUserRole();
                var userCols = string.IsNullOrWhiteSpace(userColumns) || userColumns.Trim().Equals("none", StringComparison.OrdinalIgnoreCase) ? new List<string>() : userColumns.Split(',').Select(c => c.Trim()).ToList();
                var taskCols = string.IsNullOrWhiteSpace(taskColumns) || taskColumns.Trim().Equals("none", StringComparison.OrdinalIgnoreCase) ? new List<string>() : taskColumns.Split(',').Select(c => c.Trim()).ToList();
                var logCols = string.IsNullOrWhiteSpace(logColumns) || logColumns.Trim().Equals("none", StringComparison.OrdinalIgnoreCase) ? new List<string>() : logColumns.Split(',').Select(c => c.Trim()).ToList();
                var fileBytes = await _reportService.GenerateExcelReportAsync(userId, role, userCols, taskCols, logCols);
                var fileName = $"TaskManager_Report_{role}_{TimeHelper.Now:yyyyMMdd_HHmmss}.xlsx";
                await _reportService.SaveReportRecordAsync(userId, role, fileName);
                await _hubContext.Clients.All.SendAsync("ReportDataChanged");
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"REPORT DOWNLOAD ERROR: {ex.Message}");
                Console.WriteLine($"STACK TRACE: {ex.StackTrace}");
                if (ex.InnerException != null)
                    Console.WriteLine($"INNER: {ex.InnerException.Message}");
                return StatusCode(500, new { message = ex.Message, stackTrace = ex.StackTrace });
            }
        }
    }
}
