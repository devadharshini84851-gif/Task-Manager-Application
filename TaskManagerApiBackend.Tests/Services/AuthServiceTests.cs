using task_manager_api_backend.Helpers;
using Microsoft.Extensions.Configuration;
using task_manager_api_backend.Data;
using task_manager_api_backend.DTOs.Auth;
using task_manager_api_backend.Services.Auth;
using TaskManagerApiBackend.Tests.Helpers;
using User = task_manager_api_backend.Models.User;

namespace TaskManagerApiBackend.Tests.Services
{
    public class AuthServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly AuthService _authService;

        public AuthServiceTests()
        {
            _context = TestDbContextFactory.Create(Guid.NewGuid().ToString());

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "THIS_IS_A_SUPER_SECRET_KEY_BY_VARDHAN05",
                    ["Jwt:Issuer"] = "TaskManagerAPI",
                    ["Jwt:Audience"] = "TaskManagerClient",
                    ["Jwt:DurationInMinutes"] = "60"
                })
                .Build();

            _authService = new AuthService(_context, config);
        }

        public void Dispose() => _context.Dispose();

        private async System.Threading.Tasks.Task<User> SeedUser(string email = "test@test.com", string password = "Password123", string role = "Admin", bool isActive = true)
        {
            var user = new User
            {
                FullName = "Test User",
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = role,
                IsActive = isActive,
                FirstTimeLogin = true,
                CreatedAt = TimeHelper.Now
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        [Fact]
        public async Task LoginAsync_ValidCredentials_ReturnsLoginResponse()
        {
            var user = await SeedUser();

            var result = await _authService.LoginAsync(new LoginRequestDto
            {
                Email = "test@test.com",
                Password = "Password123"
            });

            Assert.NotNull(result);
            Assert.Equal(user.Id, result!.UserId);
            Assert.Equal("test@test.com", result.Email);
            Assert.Equal("Admin", result.Role);
            Assert.True(result.FirstTimeLogin);
            Assert.False(string.IsNullOrEmpty(result.Token));
        }

        [Fact]
        public async Task LoginAsync_WrongPassword_ReturnsNull()
        {
            await SeedUser();

            var result = await _authService.LoginAsync(new LoginRequestDto
            {
                Email = "test@test.com",
                Password = "WrongPassword"
            });

            Assert.Null(result);
        }

        [Fact]
        public async Task LoginAsync_NonExistentEmail_ReturnsNull()
        {
            var result = await _authService.LoginAsync(new LoginRequestDto
            {
                Email = "nobody@test.com",
                Password = "Password123"
            });

            Assert.Null(result);
        }

        [Fact]
        public async Task LoginAsync_InactiveUser_ReturnsNull()
        {
            await SeedUser(isActive: false);

            var result = await _authService.LoginAsync(new LoginRequestDto
            {
                Email = "test@test.com",
                Password = "Password123"
            });

            Assert.Null(result);
        }

        [Fact]
        public async Task ChangePasswordAsync_ValidPassword_ReturnsTrueAndUpdatesHash()
        {
            var user = await SeedUser();

            var result = await _authService.ChangePasswordAsync(user.Id, "NewSecurePass1");

            Assert.True(result);
            var updated = await _context.Users.FindAsync(user.Id);
            Assert.True(BCrypt.Net.BCrypt.Verify("NewSecurePass1", updated!.PasswordHash));
            Assert.False(updated.FirstTimeLogin);
        }

        [Fact]
        public async Task ChangePasswordAsync_NonExistentUser_ReturnsFalse()
        {
            var result = await _authService.ChangePasswordAsync(9999, "NewSecurePass1");

            Assert.False(result);
        }

        [Fact]
        public async Task ChangePasswordAsync_ShortPassword_ThrowsException()
        {
            var user = await SeedUser();

            var ex = await Assert.ThrowsAsync<Exception>(
                () => _authService.ChangePasswordAsync(user.Id, "short")
            );
            Assert.Contains("8 characters", ex.Message);
        }

        [Fact]
        public async Task ChangePasswordAsync_EmptyPassword_ThrowsException()
        {
            var user = await SeedUser();

            await Assert.ThrowsAsync<Exception>(
                () => _authService.ChangePasswordAsync(user.Id, "")
            );
        }

        [Fact]
        public async Task LoginAsync_GeneratesValidJwtToken()
        {
            await SeedUser(role: "Creator");

            var result = await _authService.LoginAsync(new LoginRequestDto
            {
                Email = "test@test.com",
                Password = "Password123"
            });

            Assert.NotNull(result);
            var parts = result!.Token.Split('.');
            Assert.Equal(3, parts.Length);
        }
    }
}
