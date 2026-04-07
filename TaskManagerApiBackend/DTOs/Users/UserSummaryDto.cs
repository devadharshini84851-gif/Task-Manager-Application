namespace task_manager_api_backend.DTOs.Users
{
    public class UserSummaryDto
    {
        public int AdminCount { get; set; }
        public int CreatorCount { get; set; }
        public int AssigneeCount { get; set; }
        public int ActiveCount { get; set; }
        public int InactiveCount { get; set; }
        public int FirstTimeLoginTrueCount { get; set; }
        public int FirstTimeLoginFalseCount { get; set; }
        public List<UserExperienceDto> Experiences { get; set; } = new();
    }
    public class UserExperienceDto
    {
        public int UserId { get; set; }
        public int ExperienceInDays { get; set; }
    }
}
