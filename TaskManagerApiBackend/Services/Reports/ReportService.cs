using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Reports;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Services.Reports;
using Report = task_manager_api_backend.Models.Report;

namespace task_manger_api_backend.Services.Reports
{
    public class ReportService : IReportService
    {
        private readonly ApplicationDbContext _context;
        public ReportService(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<List<ReportResponseDto>> GetReportsAsync()
        {
            return await _context.Reports.Include(r => r.GeneratedByUser).OrderByDescending(r => r.GeneratedAt).Select(r => new ReportResponseDto
            {
                Id = r.Id,
                Type = r.Type,
                ReferenceId = r.ReferenceId,
                FilePath = r.FilePath,
                GeneratedAt = r.GeneratedAt,
                GeneratedByUserId = r.GeneratedByUserId,
                GeneratedByUserName = r.GeneratedByUser.FullName
            }).ToListAsync();
        }
        public async Task<ReportResponseDto?> GetReportByIdAsync(int reportId)
        {

            return await _context.Reports.Where(r => r.Id == reportId).Include(r => r.GeneratedByUser).Select(r => new ReportResponseDto
            {
                Id = r.Id,
                Type = r.Type,
                ReferenceId = r.ReferenceId,
                FilePath = r.FilePath,
                GeneratedAt = r.GeneratedAt,
                GeneratedByUserId = r.GeneratedByUserId,
                GeneratedByUserName = r.GeneratedByUser.FullName
            }).FirstOrDefaultAsync();          
            
        }
        public async Task<ReportSummaryDto> GetReportSummaryAsync()
        {
            return await _context.Reports.GroupBy(r => 1).Select(g => new ReportSummaryDto
            {
                TotalReports = g.Count(),
                TotalTaskReports = g.Count(r => r.Type == "Task"),
                TotalUserReports = g.Count(r => r.Type == "User")
            }).FirstOrDefaultAsync() ?? new ReportSummaryDto();
        }

        public async Task<PagedResult<ReportResponseDto>> GetReportsPagedAsync(int page, int pageSize)
        {
            var totalCount = await _context.Reports.CountAsync();
            var items = await _context.Reports.Include(r => r.GeneratedByUser).OrderByDescending(r => r.GeneratedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new ReportResponseDto
                {
                    Id = r.Id,
                    Type = r.Type,
                    ReferenceId = r.ReferenceId,
                    FilePath = r.FilePath,
                    GeneratedAt = r.GeneratedAt,
                    GeneratedByUserId = r.GeneratedByUserId,
                    GeneratedByUserName = r.GeneratedByUser.FullName
                }).ToListAsync();
            return new PagedResult<ReportResponseDto> { Items = items, Page = page, PageSize = pageSize, TotalCount = totalCount };
        }

        public async Task SaveReportRecordAsync(int userId, string role, string fileName)
        {
            var report = new Report
            {
                Type = role,
                ReferenceId = userId,
                FilePath = fileName,
                GeneratedAt = TimeHelper.Now,
                GeneratedByUserId = userId
            };
            _context.Reports.Add(report);
            await _context.SaveChangesAsync();
        }

        public async Task<byte[]> GenerateExcelReportAsync(int userId, string role, List<string>? userColumns = null, List<string>? taskColumns = null, List<string>? logColumns = null)
        {
            using var workbook = new XLWorkbook();

            var allUserCols = new List<string> { "ID", "Full Name", "Email", "Role", "Is Active", "First Time Login", "Created At" };
            var allTaskCols = new List<string> { "ID", "Title", "Description", "Category", "Priority", "Status", "Deadline", "Creator", "Assignee", "Created At", "Updated At", "Total Hours" };
            var allLogCols = new List<string> { "ID", "Task ID", "Action Type", "Previous Status", "Current Status", "Comment", "Updated By User ID", "Updated At", "Time Taken (Hours)" };

            var selectedUserCols = userColumns == null ? allUserCols : userColumns.Where(c => allUserCols.Contains(c)).ToList();
            var selectedTaskCols = taskColumns == null ? allTaskCols : taskColumns.Where(c => allTaskCols.Contains(c)).ToList();
            var selectedLogCols = logColumns == null ? allLogCols : logColumns.Where(c => allLogCols.Contains(c)).ToList();

            if (role == "Admin" && selectedUserCols.Count > 0)
            {
                var users = await _context.Users.OrderBy(u => u.Id).ToListAsync();
                var ws = workbook.Worksheets.Add("Users");

                for (int c = 0; c < selectedUserCols.Count; c++)
                    ws.Cell(1, c + 1).SetValue(selectedUserCols[c]);
                StyleHeader(ws, selectedUserCols.Count);

                for (int i = 0; i < users.Count; i++)
                {
                    var u = users[i];
                    int r = i + 2;
                    for (int c = 0; c < selectedUserCols.Count; c++)
                    {
                        var cell = ws.Cell(r, c + 1);
                        switch (selectedUserCols[c])
                        {
                            case "ID": cell.SetValue(u.Id); break;
                            case "Full Name": cell.SetValue(u.FullName); break;
                            case "Email": cell.SetValue(u.Email); break;
                            case "Role": cell.SetValue(u.Role); break;
                            case "Is Active": cell.SetValue(u.IsActive ? "Yes" : "No"); break;
                            case "First Time Login": cell.SetValue(u.FirstTimeLogin ? "Yes" : "No"); break;
                            case "Created At": cell.SetValue(u.CreatedAt.ToString("yyyy-MM-dd HH:mm")); break;
                            default: cell.SetValue(""); break;
                        }
                    }
                }
                ws.Columns().AdjustToContents();
            }

            if (selectedTaskCols.Count > 0)
            {
                var taskQuery = _context.Tasks.Include(t => t.Creator).Include(t => t.Assignee).AsQueryable();
                if (role == "Creator") taskQuery = taskQuery.Where(t => t.CreatorId == userId);
                else if (role == "Assignee") taskQuery = taskQuery.Where(t => t.AssigneeId == userId);

                var tasks = await taskQuery.OrderBy(t => t.Id).ToListAsync();
                var ws = workbook.Worksheets.Add("Tasks");

                for (int c = 0; c < selectedTaskCols.Count; c++)
                    ws.Cell(1, c + 1).SetValue(selectedTaskCols[c]);
                StyleHeader(ws, selectedTaskCols.Count);

                for (int i = 0; i < tasks.Count; i++)
                {
                    var t = tasks[i];
                    int r = i + 2;
                    for (int c = 0; c < selectedTaskCols.Count; c++)
                    {
                        var cell = ws.Cell(r, c + 1);
                        switch (selectedTaskCols[c])
                        {
                            case "ID": cell.SetValue(t.Id); break;
                            case "Title": cell.SetValue(t.Title); break;
                            case "Description": cell.SetValue(t.Description ?? ""); break;
                            case "Category": cell.SetValue(t.CategoryTag ?? ""); break;
                            case "Priority": cell.SetValue(t.Priority); break;
                            case "Status": cell.SetValue(t.Status); break;
                            case "Deadline": cell.SetValue(t.Deadline.ToString("yyyy-MM-dd HH:mm")); break;
                            case "Creator": cell.SetValue(t.Creator?.FullName ?? ""); break;
                            case "Assignee": cell.SetValue(t.Assignee?.FullName ?? ""); break;
                            case "Created At": cell.SetValue(t.CreatedAt.ToString("yyyy-MM-dd HH:mm")); break;
                            case "Updated At": cell.SetValue(t.UpdatedAt?.ToString("yyyy-MM-dd HH:mm") ?? ""); break;
                            case "Total Hours":
                                var now = TimeHelper.Now;
                                var endTime = t.IsDeleted ? (t.DeletedAt ?? now) :
                                    (t.Status == "Done" || t.Status == "Approved") ? (t.UpdatedAt ?? now) : now;
                                cell.SetValue(Math.Round(endTime.Subtract(t.CreatedAt).TotalHours, 1));
                                break;
                            default: cell.SetValue(""); break;
                        }
                    }
                }
                ws.Columns().AdjustToContents();
            }

            if (selectedLogCols.Count > 0)
            {
                var logQuery = _context.Logs.AsQueryable();
                if (role == "Creator")
                {
                    var creatorTaskIds = await _context.Tasks.Where(t => t.CreatorId == userId).Select(t => t.Id).ToListAsync();
                    logQuery = logQuery.Where(l => creatorTaskIds.Contains(l.TaskItemId));
                }
                else if (role == "Assignee")
                {
                    var assigneeTaskIds = await _context.Tasks.Where(t => t.AssigneeId == userId).Select(t => t.Id).ToListAsync();
                    logQuery = logQuery.Where(l => assigneeTaskIds.Contains(l.TaskItemId));
                }

                var logs = await logQuery.OrderBy(l => l.Id).ToListAsync();

                var taskIds = logs.Select(l => l.TaskItemId).Distinct().ToList();
                var taskCreatedAtMap = await _context.Tasks.Where(t => taskIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.CreatedAt);
                var logsByTask = logs.GroupBy(l => l.TaskItemId).ToDictionary(g => g.Key, g => g.OrderBy(l => l.UpdatedAt).ToList());
                foreach (var kvp in logsByTask)
                {
                    var taskLogs = kvp.Value;
                    var taskStart = taskCreatedAtMap.GetValueOrDefault(kvp.Key, taskLogs[0].UpdatedAt);
                    for (int idx = 0; idx < taskLogs.Count; idx++)
                    {
                        if (taskLogs[idx].TimeTakenHours == null)
                        {
                            var prevTime = idx == 0 ? taskStart : taskLogs[idx - 1].UpdatedAt;
                            taskLogs[idx].TimeTakenHours = (int)Math.Round((taskLogs[idx].UpdatedAt - prevTime).TotalHours);
                        }
                    }
                }

                var ws = workbook.Worksheets.Add("Logs");

                for (int c = 0; c < selectedLogCols.Count; c++)
                    ws.Cell(1, c + 1).SetValue(selectedLogCols[c]);
                StyleHeader(ws, selectedLogCols.Count);

                for (int i = 0; i < logs.Count; i++)
                {
                    var l = logs[i];
                    int r = i + 2;
                    for (int c = 0; c < selectedLogCols.Count; c++)
                    {
                        var cell = ws.Cell(r, c + 1);
                        switch (selectedLogCols[c])
                        {
                            case "ID": cell.SetValue(l.Id); break;
                            case "Task ID": cell.SetValue(l.TaskItemId); break;
                            case "Action Type": cell.SetValue(l.ActionType ?? ""); break;
                            case "Previous Status": cell.SetValue(l.PreviousStatus ?? ""); break;
                            case "Current Status": cell.SetValue(l.CurrentStatus ?? ""); break;
                            case "Comment": cell.SetValue(l.Comment ?? ""); break;
                            case "Updated By User ID": cell.SetValue(l.UpdatedByUserId); break;
                            case "Updated At": cell.SetValue(l.UpdatedAt.ToString("yyyy-MM-dd HH:mm")); break;
                            case "Time Taken (Hours)": cell.SetValue(l.TimeTakenHours?.ToString() ?? ""); break;
                            default: cell.SetValue(""); break;
                        }
                    }
                }
                ws.Columns().AdjustToContents();
            }

            if (workbook.Worksheets.Count == 0)
                workbook.Worksheets.Add("Report");

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void StyleHeader(IXLWorksheet ws, int colCount)
        {
            var headerRange = ws.Range(1, 1, 1, colCount);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#6366f1");
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        }
    }
}
