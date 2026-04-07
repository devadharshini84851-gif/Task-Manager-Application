using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Moq;
using task_manager_api_backend.Controllers;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Users;
using task_manager_api_backend.Hubs;
using task_manager_api_backend.Models;
using task_manager_api_backend.Helpers;
using task_manager_api_backend.Services.Users;
using TaskManagerApiBackend.Tests.Helpers;

namespace TaskManagerApiBackend.Tests.Controllers
{
    public class UsersControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly Mock<IUserService> _mockUserService;
        private readonly Mock<IHubContext<NotificationHub>> _mockHubContext;
        private readonly UsersController _controller;

        public UsersControllerTests()
        {
            _context = TestDbContextFactory.Create(Guid.NewGuid().ToString());
            _mockUserService = new Mock<IUserService>();
            _mockHubContext = new Mock<IHubContext<NotificationHub>>();

            var mockClients = new Mock<IHubClients>();
            var mockAll = new Mock<IClientProxy>();
            var mockGroup = new Mock<IClientProxy>();
            mockClients.Setup(c => c.All).Returns(mockAll.Object);
            mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockGroup.Object);
            _mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

            _controller = new UsersController(_context, _mockUserService.Object, _mockHubContext.Object);
            SetUser(1, "Admin");
        }

        public void Dispose() => _context.Dispose();

        private void SetUser(int userId, string role)
        {
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = ClaimsPrincipalHelper.Create(userId, role)
                }
            };
        }

        private async System.Threading.Tasks.Task<User> SeedAdmin()
        {
            var admin = new User
            {
                FullName = "Admin User",
                Email = "admin@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin@123"),
                Role = "Admin",
                IsActive = true,
                FirstTimeLogin = false,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(admin);
            await _context.SaveChangesAsync();
            SetUser(admin.Id, "Admin");
            return admin;
        }

        private async System.Threading.Tasks.Task SeedMultipleUsers()
        {
            _context.Users.AddRange(
                new User { FullName = "Admin", Email = "admin@test.com", PasswordHash = "h", Role = "Admin", IsActive = true, CreatedAt = TimeHelper.Now },
                new User { FullName = "Creator", Email = "creator@test.com", PasswordHash = "h", Role = "Creator", IsActive = true, CreatedAt = TimeHelper.Now },
                new User { FullName = "Assignee", Email = "assignee@test.com", PasswordHash = "h", Role = "Assignee", IsActive = true, CreatedAt = TimeHelper.Now }
            );
            await _context.SaveChangesAsync();
            var adminId = _context.Users.First(u => u.Role == "Admin").Id;
            SetUser(adminId, "Admin");
        }

        [Fact]
        public async System.Threading.Tasks.Task GetAllUsers_ReturnsOkWithUsers()
        {
            await SeedMultipleUsers();

            var result = await _controller.GetAllUsers();

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(ok.Value);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetMentionableUsers_ReturnsActiveUsers()
        {
            await SeedMultipleUsers();

            var result = await _controller.GetMentionableUsers();

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetAssignees_ReturnsAssignees()
        {
            await SeedMultipleUsers();

            var result = await _controller.GetAssignees();

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(ok.Value);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUserById_Admin_ReturnsOk()
        {
            await SeedMultipleUsers();
            var userId = _context.Users.First(u => u.Role == "Creator").Id;

            var result = await _controller.GetUserById(userId);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUserById_SameUser_ReturnsOk()
        {
            await SeedMultipleUsers();
            var creatorId = _context.Users.First(u => u.Role == "Creator").Id;
            SetUser(creatorId, "Creator");

            var result = await _controller.GetUserById(creatorId);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUserById_DifferentUser_Returns403()
        {
            await SeedMultipleUsers();
            var creatorId = _context.Users.First(u => u.Role == "Creator").Id;
            var assigneeId = _context.Users.First(u => u.Role == "Assignee").Id;
            SetUser(creatorId, "Creator");

            var result = await _controller.GetUserById(assigneeId);

            var statusResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(403, statusResult.StatusCode);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUserById_NotFound_ReturnsNotFound()
        {
            await SeedAdmin();

            var result = await _controller.GetUserById(9999);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateUser_ValidRequest_ReturnsOk()
        {
            var admin = await SeedAdmin();
            var request = new CreateUserDto
            {
                FullName = "New User",
                Email = "new@test.com",
                Password = "Pass1234",
                Role = "Creator"
            };

            var result = await _controller.CreateUser(request);

            Assert.IsType<OkObjectResult>(result);
            Assert.True(_context.Users.Any(u => u.Email == "new@test.com"));
        }

        [Fact]
        public async System.Threading.Tasks.Task CreateUser_DuplicateEmail_ReturnsBadRequest()
        {
            var admin = await SeedAdmin();
            var request = new CreateUserDto
            {
                FullName = "Dupe",
                Email = "admin@test.com",
                Password = "Pass1234",
                Role = "Creator"
            };

            var result = await _controller.CreateUser(request);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateUser_AdminUpdatesUser_ReturnsOk()
        {
            await SeedMultipleUsers();
            var creatorId = _context.Users.First(u => u.Role == "Creator").Id;
            var request = new UpdateUserDto { FullName = "Updated Creator" };

            var result = await _controller.UpdateUser(creatorId, request);

            Assert.IsType<OkObjectResult>(result);
            var updated = await _context.Users.FindAsync(creatorId);
            Assert.Equal("Updated Creator", updated!.FullName);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateUser_UserNotFound_ReturnsNotFound()
        {
            await SeedAdmin();
            var request = new UpdateUserDto { FullName = "Ghost" };

            var result = await _controller.UpdateUser(9999, request);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateUser_NonAdminDifferentUser_Returns403()
        {
            await SeedMultipleUsers();
            var creatorId = _context.Users.First(u => u.Role == "Creator").Id;
            var assigneeId = _context.Users.First(u => u.Role == "Assignee").Id;
            SetUser(creatorId, "Creator");

            var result = await _controller.UpdateUser(assigneeId, new UpdateUserDto { FullName = "Hack" });

            var statusResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(403, statusResult.StatusCode);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateUser_DeactivateSelf_ReturnsBadRequest()
        {
            var admin = await SeedAdmin();

            var result = await _controller.UpdateUser(admin.Id, new UpdateUserDto { IsActive = false });

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task UpdateUser_DeactivateOther_ReturnsOk()
        {
            await SeedMultipleUsers();
            var creatorId = _context.Users.First(u => u.Role == "Creator").Id;

            var result = await _controller.UpdateUser(creatorId, new UpdateUserDto { IsActive = false });

            Assert.IsType<OkObjectResult>(result);
            var updated = await _context.Users.FindAsync(creatorId);
            Assert.False(updated!.IsActive);
        }

        [Fact]
        public async System.Threading.Tasks.Task DeleteUser_ValidUser_ReturnsOk()
        {
            await SeedMultipleUsers();
            var assigneeId = _context.Users.First(u => u.Role == "Assignee").Id;

            var result = await _controller.DeleteUser(assigneeId);

            Assert.IsType<OkObjectResult>(result);
            Assert.Null(await _context.Users.FindAsync(assigneeId));
        }

        [Fact]
        public async System.Threading.Tasks.Task DeleteUser_Self_ReturnsBadRequest()
        {
            var admin = await SeedAdmin();

            var result = await _controller.DeleteUser(admin.Id);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task DeleteUser_NotFound_ReturnsNotFound()
        {
            await SeedAdmin();

            var result = await _controller.DeleteUser(9999);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task DeleteUser_WithActiveTasks_ReturnsBadRequest()
        {
            await SeedMultipleUsers();
            var creatorId = _context.Users.First(u => u.Role == "Creator").Id;
            var assigneeId = _context.Users.First(u => u.Role == "Assignee").Id;

            _context.Tasks.Add(new task_manager_api_backend.Models.Task
            {
                Title = "Active Task",
                Description = "D",
                CategoryTag = "Cat",
                Priority = "High",
                Status = "ToDo",
                Deadline = TimeHelper.Now.AddDays(7),
                CreatorId = creatorId,
                AssigneeId = assigneeId,
                IsDeleted = false,
                CreatedAt = TimeHelper.Now
            });
            await _context.SaveChangesAsync();

            var result = await _controller.DeleteUser(creatorId);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUsersAsync_ReturnsOk()
        {
            var paged = new task_manager_api_backend.DTOs.Common.PagedResult<UserResponseDto>
            {
                Items = new List<UserResponseDto>(),
                TotalCount = 0,
                Page = 1,
                PageSize = 10
            };
            _mockUserService.Setup(s => s.GetUsersFilterAsync(It.IsAny<UserFilterDto>())).ReturnsAsync(paged);

            var result = await _controller.GetUsersAsync(null, null, null, null, 1, 10);

            Assert.IsType<OkObjectResult>(result);
        }
    }
}
