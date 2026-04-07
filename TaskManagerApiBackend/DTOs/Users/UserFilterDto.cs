namespace task_manager_api_backend.DTOs.Users
{
    public class UserFilterDto
    {
        public string? Role { get; set; }
        public bool? IsActive { get; set;  }
        public bool? IsFirstTimeLogin { get; set; }
        public string? Search { get; set;  }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortColumn { get; set; }
        public string? SortDirection { get; set; }
    }
}
