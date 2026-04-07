namespace task_manger_api_backend.DTOs.Logs
{
    public class LogFilterDto
    {
        public string? ActionType { get; set;  }
        public string? PreviousStatus { get; set; }
        public string? CurrentStatus { get; set; }
        public string? Search { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortColumn { get; set; }
        public string? SortDirection { get; set; }
    }
}
