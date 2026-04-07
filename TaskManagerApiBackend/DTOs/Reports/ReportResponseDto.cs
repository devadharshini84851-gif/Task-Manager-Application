namespace task_manager_api_backend.DTOs.Reports
{
    public class ReportResponseDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = null!;
        public int ReferenceId { get; set; }
        public string FilePath { get; set; } = null!;
        public DateTime GeneratedAt { get; set; }
        public int GeneratedByUserId { get; set; }
        public string GeneratedByUserName { get; set; } = null!;
    }
}
