using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Users;
using task_manager_api_backend.Models;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Services.Users;
using TaskManagerApiBackend.Tests.Helpers;

namespace TaskManagerApiBackend.Tests.Services
{
    public class UserServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly UserService _userService;

        public UserServiceTests()
        {
            _context = TestDbContextFactory.Create(Guid.NewGuid().ToString());
            _userService = new UserService(_context);
        }

        public void Dispose() => _context.Dispose();

        private async System.Threading.Tasks.Task SeedUsers()
        {
            _context.Users.AddRange(
                new User { FullName = "Alice Admin", Email = "alice@test.com", PasswordHash = "h", Role = "Admin", IsActive = true, FirstTimeLogin = false, CreatedAt = TimeHelper.Now },
                new User { FullName = "Bob Creator", Email = "bob@test.com", PasswordHash = "h", Role = "Creator", IsActive = true, FirstTimeLogin = true, CreatedAt = TimeHelper.Now },
                new User { FullName = "Charlie Assignee", Email = "charlie@test.com", PasswordHash = "h", Role = "Assignee", IsActive = false, FirstTimeLogin = true, CreatedAt = TimeHelper.Now },
                new User { FullName = "Diana Creator", Email = "diana@test.com", PasswordHash = "h", Role = "Creator", IsActive = true, FirstTimeLogin = false, CreatedAt = TimeHelper.Now }
            );
            await _context.SaveChangesAsync();
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_NoFilter_ReturnsAll()
        {
            await SeedUsers();
            var filter = new UserFilterDto { Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal(4, result.TotalCount);
            Assert.Equal(4, result.Items.Count);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_FilterByRole_ReturnsMatching()
        {
            await SeedUsers();
            var filter = new UserFilterDto { Role = "Creator", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal(2, result.TotalCount);
            Assert.All(result.Items, u => Assert.Equal("Creator", u.Role));
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_FilterByIsActive_ReturnsActive()
        {
            await SeedUsers();
            var filter = new UserFilterDto { IsActive = true, Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal(3, result.TotalCount);
            Assert.All(result.Items, u => Assert.True(u.IsActive));
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_FilterByInactive_ReturnsInactive()
        {
            await SeedUsers();
            var filter = new UserFilterDto { IsActive = false, Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Single(result.Items);
            Assert.False(result.Items[0].IsActive);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_FilterByFirstTimeLogin_ReturnsMatching()
        {
            await SeedUsers();
            var filter = new UserFilterDto { IsFirstTimeLogin = true, Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal(2, result.TotalCount);
            Assert.All(result.Items, u => Assert.True(u.FirstTimeLogin));
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_SearchByName_ReturnsMatching()
        {
            await SeedUsers();
            var filter = new UserFilterDto { Search = "alice", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Single(result.Items);
            Assert.Equal("Alice Admin", result.Items[0].FullName);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_SearchByEmail_ReturnsMatching()
        {
            await SeedUsers();
            var filter = new UserFilterDto { Search = "diana@test", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Single(result.Items);
            Assert.Equal("diana@test.com", result.Items[0].Email);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_SortByFullNameAsc_ReturnsSorted()
        {
            await SeedUsers();
            var filter = new UserFilterDto { SortColumn = "fullname", SortDirection = "asc", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal("Alice Admin", result.Items[0].FullName);
            Assert.Equal("Diana Creator", result.Items[3].FullName);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_SortByFullNameDesc_ReturnsSorted()
        {
            await SeedUsers();
            var filter = new UserFilterDto { SortColumn = "fullname", SortDirection = "desc", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal("Diana Creator", result.Items[0].FullName);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_SortById_ReturnsSorted()
        {
            await SeedUsers();
            var filter = new UserFilterDto { SortColumn = "id", SortDirection = "asc", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.True(result.Items[0].Id < result.Items[1].Id);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_SortByEmail_ReturnsSorted()
        {
            await SeedUsers();
            var filter = new UserFilterDto { SortColumn = "email", SortDirection = "asc", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal("alice@test.com", result.Items[0].Email);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_SortByRole_ReturnsSorted()
        {
            await SeedUsers();
            var filter = new UserFilterDto { SortColumn = "role", SortDirection = "asc", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal("Admin", result.Items[0].Role);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_SortByIsActive_ReturnsSorted()
        {
            await SeedUsers();
            var filter = new UserFilterDto { SortColumn = "isactive", SortDirection = "asc", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.False(result.Items[0].IsActive);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_SortByFirstTimeLogin_ReturnsSorted()
        {
            await SeedUsers();
            var filter = new UserFilterDto { SortColumn = "firsttimelogin", SortDirection = "asc", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.False(result.Items[0].FirstTimeLogin);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_DefaultSort_SortsByCreatedAt()
        {
            await SeedUsers();
            var filter = new UserFilterDto { SortColumn = null, Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal(4, result.Items.Count);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_Pagination_ReturnsCorrectPage()
        {
            await SeedUsers();
            var filter = new UserFilterDto { Page = 1, PageSize = 2 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal(4, result.TotalCount);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal(1, result.Page);
            Assert.Equal(2, result.PageSize);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_Page2_ReturnsRemainingItems()
        {
            await SeedUsers();
            var filter = new UserFilterDto { Page = 2, PageSize = 2 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Equal(4, result.TotalCount);
            Assert.Equal(2, result.Items.Count);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersFilterAsync_CombinedFilters_ReturnsCorrect()
        {
            await SeedUsers();
            var filter = new UserFilterDto { Role = "Creator", IsActive = true, Search = "bob", Page = 1, PageSize = 10 };

            var result = await _userService.GetUsersFilterAsync(filter);

            Assert.Single(result.Items);
            Assert.Equal("Bob Creator", result.Items[0].FullName);
        }
    }
}
