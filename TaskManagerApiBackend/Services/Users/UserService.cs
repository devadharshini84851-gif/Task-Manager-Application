using Microsoft.EntityFrameworkCore;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Common;
using task_manager_api_backend.DTOs.Users;
using task_manager_api_backend.Services.Users;

namespace task_manager_api_backend.Services.Users
{
    public class UserService:IUserService
    {
        private readonly ApplicationDbContext _context;
        public UserService(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<PagedResult<UserResponseDto>> GetUsersFilterAsync(UserFilterDto filter)
        {
            var query=_context.Users.AsQueryable();
            if (!string.IsNullOrWhiteSpace(filter.Role)) query = query.Where(u => u.Role == filter.Role);
            if(filter.IsActive.HasValue) query = query.Where(u => u.IsActive == filter.IsActive.Value);
            if(filter.IsFirstTimeLogin.HasValue) query = query.Where(u => u.FirstTimeLogin == filter.IsFirstTimeLogin.Value);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var search=filter.Search.ToLower();
                query=query.Where(u=>u.FullName.ToLower().Contains(search) || u.Email.ToLower().Contains(search));
            }
            var totalCount = await query.CountAsync();
            bool desc = string.Equals(filter.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
            IOrderedQueryable<Models.User> ordered = filter.SortColumn?.ToLower() switch
            {
                "id" => desc ? query.OrderByDescending(u => u.Id) : query.OrderBy(u => u.Id),
                "fullname" => desc ? query.OrderByDescending(u => u.FullName) : query.OrderBy(u => u.FullName),
                "email" => desc ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
                "role" => desc ? query.OrderByDescending(u => u.Role) : query.OrderBy(u => u.Role),
                "isactive" => desc ? query.OrderByDescending(u => u.IsActive) : query.OrderBy(u => u.IsActive),
                "firsttimelogin" => desc ? query.OrderByDescending(u => u.FirstTimeLogin) : query.OrderBy(u => u.FirstTimeLogin),
                _ => query.OrderBy(u => u.CreatedAt)
            };
            var items = await ordered
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(u => new UserResponseDto
            {
                Id=u.Id,
                FullName=u.FullName,
                Email=u.Email,
                Role=u.Role,
                IsActive=u.IsActive,
                FirstTimeLogin=u.FirstTimeLogin,
                CreatedAt=u.CreatedAt
            }).ToListAsync();
            return new PagedResult<UserResponseDto> { Items = items, Page = filter.Page, PageSize = filter.PageSize, TotalCount = totalCount };
        }
    }
}
