using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using task_manager_api_backend.DTOs.Auth;
using task_manager_api_backend.Services.Auth;
using task_manager_api_backend.DTOs.Auth;
using task_manager_api_backend.Extensions;

namespace task_manager_api_backend.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequestDto request)
        {
            var result = await _authService.LoginAsync(request);

            if (result == null)
                return Unauthorized(new { message = "Invalid credentials" });

            return Ok(result);
        }
        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordDto request)
        {
            var userId = User.GetUserId();
            var result = await _authService.ChangePasswordAsync(userId, request.NewPassword);
            if (!result) return BadRequest(new { message = "User not found" });
            return Ok(new { message = "Password Updated Successfully" });
        }
    }
}
