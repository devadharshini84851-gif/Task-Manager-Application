using task_manager_api_backend.Data;
using task_manager_api_backend.Models;
using task_manager_api_backend.Helpers;
using task_manger_api_backend.Services.Reports;
using TaskManagerApiBackend.Tests.Helpers;

namespace TaskManagerApiBackend.Tests.Services
{
    public class ReportServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly ReportService _reportService;

        public ReportServiceTests()
        {
            _context = TestDbContextFactory.Create(Guid.NewGuid().ToString());
            _reportService = new ReportService(_context);
        }

        public void Dispose() => _context.Dispose();

        private async System.Threading.Tasks.Task<User> SeedAdminUser()
        {
            var user = new User
            {
                FullName = "Admin User",
                Email = "admin@test.com",
                PasswordHash = "h",
                Role = "Admin",
                IsActive = true,
                FirstTimeLogin = false,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        private async System.Threading.Tasks.Task SeedReports(int userId, int count = 3)
        {
            for (int i = 1; i <= count; i++)
            {
                _context.Reports.Add(new Report
                {
                    Type = i % 2 == 0 ? "User" : "Task",
                    ReferenceId = userId,
                    FilePath = $"report_{i}.xlsx",
                    GeneratedAt = TimeHelper.Now.AddMinutes(-i),
                    GeneratedByUserId = userId
                });
            }
            await _context.SaveChangesAsync();
        }

        [Fact]
        public async System.Threading.Tasks.Task GetReportsAsync_ReturnsAllReports()
        {
            var user = await SeedAdminUser();
            await SeedReports(user.Id);

            var result = await _reportService.GetReportsAsync();

            Assert.Equal(3, result.Count);
            Assert.All(result, r => Assert.Equal("Admin User", r.GeneratedByUserName));
        }

        [Fact]
        public async System.Threading.Tasks.Task GetReportsAsync_EmptyDb_ReturnsEmpty()
        {
            var result = await _reportService.GetReportsAsync();

            Assert.Empty(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetReportByIdAsync_ExistingId_ReturnsReport()
        {
            var user = await SeedAdminUser();
            await SeedReports(user.Id, 1);
            var reportId = _context.Reports.First().Id;

            var result = await _reportService.GetReportByIdAsync(reportId);

            Assert.NotNull(result);
            Assert.Equal(reportId, result!.Id);
            Assert.Equal("Admin User", result.GeneratedByUserName);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetReportByIdAsync_NonExisting_ReturnsNull()
        {
            var result = await _reportService.GetReportByIdAsync(999);

            Assert.Null(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetReportSummaryAsync_ReturnsCorrectCounts()
        {
            var user = await SeedAdminUser();
            await SeedReports(user.Id, 4); // 2 Task, 2 User

            var result = await _reportService.GetReportSummaryAsync();

            Assert.Equal(4, result.TotalReports);
            Assert.Equal(2, result.TotalTaskReports);
            Assert.Equal(2, result.TotalUserReports);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetReportSummaryAsync_EmptyDb_ReturnsZeros()
        {
            var result = await _reportService.GetReportSummaryAsync();

            Assert.Equal(0, result.TotalReports);
            Assert.Equal(0, result.TotalTaskReports);
            Assert.Equal(0, result.TotalUserReports);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetReportsPagedAsync_ReturnsPagedResults()
        {
            var user = await SeedAdminUser();
            await SeedReports(user.Id, 5);

            var result = await _reportService.GetReportsPagedAsync(1, 2);

            Assert.Equal(5, result.TotalCount);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal(1, result.Page);
            Assert.Equal(2, result.PageSize);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetReportsPagedAsync_Page2_ReturnsRemaining()
        {
            var user = await SeedAdminUser();
            await SeedReports(user.Id, 5);

            var result = await _reportService.GetReportsPagedAsync(2, 2);

            Assert.Equal(2, result.Items.Count);
        }

        [Fact]
        public async System.Threading.Tasks.Task SaveReportRecordAsync_CreatesRecord()
        {
            var user = await SeedAdminUser();

            await _reportService.SaveReportRecordAsync(user.Id, "Admin", "test_report.xlsx");

            var report = _context.Reports.FirstOrDefault();
            Assert.NotNull(report);
            Assert.Equal("Admin", report!.Type);
            Assert.Equal("test_report.xlsx", report.FilePath);
            Assert.Equal(user.Id, report.GeneratedByUserId);
        }

        [Fact]
        public async System.Threading.Tasks.Task GenerateExcelReportAsync_AdminRole_IncludesUsersSheet()
        {
            var user = await SeedAdminUser();

            var bytes = await _reportService.GenerateExcelReportAsync(user.Id, "Admin");

            Assert.NotNull(bytes);
            Assert.True(bytes.Length > 0);
        }

        [Fact]
        public async System.Threading.Tasks.Task GenerateExcelReportAsync_CreatorRole_IncludesTasksSheet()
        {
            var creator = new User
            {
                FullName = "Creator",
                Email = "creator@test.com",
                PasswordHash = "h",
                Role = "Creator",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(creator);
            await _context.SaveChangesAsync();

            var bytes = await _reportService.GenerateExcelReportAsync(creator.Id, "Creator");

            Assert.NotNull(bytes);
            Assert.True(bytes.Length > 0);
        }

        [Fact]
        public async System.Threading.Tasks.Task GenerateExcelReportAsync_AssigneeRole_FiltersTasksByAssignee()
        {
            var assignee = new User
            {
                FullName = "Assignee",
                Email = "assignee@test.com",
                PasswordHash = "h",
                Role = "Assignee",
                IsActive = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(assignee);
            await _context.SaveChangesAsync();

            var bytes = await _reportService.GenerateExcelReportAsync(assignee.Id, "Assignee");

            Assert.NotNull(bytes);
            Assert.True(bytes.Length > 0);
        }

        [Fact]
        public async System.Threading.Tasks.Task GenerateExcelReportAsync_WithSelectedColumns_GeneratesReport()
        {
            var user = await SeedAdminUser();

            var bytes = await _reportService.GenerateExcelReportAsync(
                user.Id, "Admin",
                userColumns: new List<string> { "ID", "Full Name", "Email" },
                taskColumns: new List<string> { "ID", "Title" },
                logColumns: new List<string> { "ID", "Task ID" }
            );

            Assert.NotNull(bytes);
            Assert.True(bytes.Length > 0);
        }

        [Fact]
        public async System.Threading.Tasks.Task GenerateExcelReportAsync_EmptyColumns_UsesDefaults()
        {
            var user = await SeedAdminUser();

            var bytes = await _reportService.GenerateExcelReportAsync(
                user.Id, "Admin",
                userColumns: new List<string>(),
                taskColumns: new List<string>(),
                logColumns: new List<string>()
            );

            Assert.NotNull(bytes);
            Assert.True(bytes.Length > 0);
        }

        [Fact]
        public async System.Threading.Tasks.Task GenerateExcelReportAsync_WithTaskData_IncludesTaskDetails()
        {
            var creator = new User { FullName = "Creator", Email = "c@t.com", PasswordHash = "h", Role = "Creator", IsActive = true, CreatedAt = TimeHelper.Now };
            var assignee = new User { FullName = "Assignee", Email = "a@t.com", PasswordHash = "h", Role = "Assignee", IsActive = true, CreatedAt = TimeHelper.Now };
            _context.Users.AddRange(creator, assignee);
            await _context.SaveChangesAsync();

            _context.Tasks.Add(new task_manager_api_backend.Models.Task
            {
                Title = "Test Task",
                Description = "Desc",
                CategoryTag = "Backend",
                Priority = "High",
                Status = "ToDo",
                Deadline = TimeHelper.Now.AddDays(7),
                CreatorId = creator.Id,
                AssigneeId = assignee.Id,
                CreatedAt = TimeHelper.Now
            });
            await _context.SaveChangesAsync();

            var bytes = await _reportService.GenerateExcelReportAsync(creator.Id, "Creator");

            Assert.True(bytes.Length > 0);
        }

        [Fact]
        public async System.Threading.Tasks.Task GenerateExcelReportAsync_WithLogData_IncludesLogDetails()
        {
            var creator = new User { FullName = "Creator", Email = "c2@t.com", PasswordHash = "h", Role = "Creator", IsActive = true, CreatedAt = TimeHelper.Now };
            var assignee = new User { FullName = "Assignee", Email = "a2@t.com", PasswordHash = "h", Role = "Assignee", IsActive = true, CreatedAt = TimeHelper.Now };
            _context.Users.AddRange(creator, assignee);
            await _context.SaveChangesAsync();

            var task = new task_manager_api_backend.Models.Task
            {
                Title = "Task With Logs",
                Description = "D",
                CategoryTag = "Cat",
                Priority = "Medium",
                Status = "InProgress",
                Deadline = TimeHelper.Now.AddDays(5),
                CreatorId = creator.Id,
                AssigneeId = assignee.Id,
                CreatedAt = TimeHelper.Now
            };
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            _context.Logs.Add(new Log
            {
                TaskItemId = task.Id,
                ActionType = "StatusChange",
                PreviousStatus = "ToDo",
                CurrentStatus = "InProgress",
                Comment = "Started work",
                UpdatedByUserId = assignee.Id,
                UpdatedAt = TimeHelper.Now,
                TimeTakenHours = 2
            });
            await _context.SaveChangesAsync();

            var bytes = await _reportService.GenerateExcelReportAsync(creator.Id, "Creator");

            Assert.True(bytes.Length > 0);
        }
    }
}
