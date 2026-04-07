using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;
using task_manager_api_backend.Controllers;
using task_manager_api_backend.DTOs.Auth;
using task_manager_api_backend.Services.Auth;

namespace TaskManagerApiBackend.Tests.Controllers
{
    public class AuthControllerTests
    {
        private readonly Mock<IAuthService> _mockAuthService;
        private readonly AuthController _controller;

        public AuthControllerTests()
        {
            _mockAuthService = new Mock<IAuthService>();
            _controller = new AuthController(_mockAuthService.Object);
        }

        private void SetUser(int userId)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, "Admin")
            };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            };
        }

        [Fact]
        public async Task Login_ValidCredentials_ReturnsOkWithToken()
        {
            var loginRequest = new LoginRequestDto { Email = "test@test.com", Password = "pass123" };
            var loginResponse = new LoginResponseDto
            {
                Token = "jwt-token",
                UserId = 1,
                Email = "test@test.com",
                Role = "Admin",
                FirstTimeLogin = true
            };
            _mockAuthService.Setup(s => s.LoginAsync(loginRequest)).ReturnsAsync(loginResponse);

            var result = await _controller.Login(loginRequest);

            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = Assert.IsType<LoginResponseDto>(okResult.Value);
            Assert.Equal("jwt-token", response.Token);
            Assert.Equal(1, response.UserId);
        }

        [Fact]
        public async Task Login_InvalidCredentials_ReturnsUnauthorized()
        {
            var loginRequest = new LoginRequestDto { Email = "bad@test.com", Password = "wrong" };
            _mockAuthService.Setup(s => s.LoginAsync(loginRequest)).ReturnsAsync((LoginResponseDto?)null);

            var result = await _controller.Login(loginRequest);

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public async Task ChangePassword_Success_ReturnsOk()
        {
            SetUser(1);
            _mockAuthService.Setup(s => s.ChangePasswordAsync(1, "NewPass123")).ReturnsAsync(true);

            var result = await _controller.ChangePassword(new ChangePasswordDto { NewPassword = "NewPass123" });

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Contains("Password Updated Successfully", okResult.Value!.ToString());
        }

        [Fact]
        public async Task ChangePassword_UserNotFound_ReturnsBadRequest()
        {
            SetUser(999);
            _mockAuthService.Setup(s => s.ChangePasswordAsync(999, "NewPass123")).ReturnsAsync(false);

            var result = await _controller.ChangePassword(new ChangePasswordDto { NewPassword = "NewPass123" });

            Assert.IsType<BadRequestObjectResult>(result);
        }
    }
}
