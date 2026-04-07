using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Reports;

namespace task_manager_api_backend.Services.Reports
{
    public interface IReportService
    {
        Task<List<ReportResponseDto>> GetReportsAsync();
        Task<ReportResponseDto?> GetReportByIdAsync(int reportId);

        Task<ReportSummaryDto> GetReportSummaryAsync();

        Task<PagedResult<ReportResponseDto>> GetReportsPagedAsync(int page, int pageSize);

        Task<byte[]> GenerateExcelReportAsync(int userId, string role, List<string>? userColumns = null, List<string>? taskColumns = null, List<string>? logColumns = null);

        Task SaveReportRecordAsync(int userId, string role, string fileName);
    }
}
