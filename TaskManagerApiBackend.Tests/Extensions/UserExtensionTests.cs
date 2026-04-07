using System.Security.Claims;
using task_manager_api_backend.Extensions;

namespace TaskManagerApiBackend.Tests.Extensions
{
    public class UserExtensionTests
    {

        [Fact]
        public void GetUserId_WithValidClaim_ReturnsId()
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, "42") };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

            var result = principal.GetUserId();

            Assert.Equal(42, result);
        }

        [Fact]
        public void GetUserId_NoClaim_ThrowsException()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity());

            var ex = Assert.Throws<Exception>(() => principal.GetUserId());
            Assert.Contains("User Id claim not found", ex.Message);
        }

        [Fact]
        public void GetUserId_EmptyClaim_ThrowsException()
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.NameIdentifier, "") };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

            Assert.Throws<Exception>(() => principal.GetUserId());
        }

        [Fact]
        public void GetUserRole_WithValidClaim_ReturnsRole()
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.Role, "Admin") };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

            var result = principal.GetUserRole();

            Assert.Equal("Admin", result);
        }

        [Fact]
        public void GetUserRole_NoClaim_ThrowsException()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity());

            var ex = Assert.Throws<Exception>(() => principal.GetUserRole());
            Assert.Contains("User Role claim not found", ex.Message);
        }

        [Fact]
        public void GetUserRole_EmptyClaim_ThrowsException()
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.Role, "") };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

            Assert.Throws<Exception>(() => principal.GetUserRole());
        }

        [Fact]
        public void GetUserEmail_WithValidClaim_ReturnsEmail()
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.Email, "user@test.com") };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

            var result = principal.GetUserEmail();

            Assert.Equal("user@test.com", result);
        }

        [Fact]
        public void GetUserEmail_NoClaim_ThrowsException()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity());

            var ex = Assert.Throws<Exception>(() => principal.GetUserEmail());
            Assert.Contains("User Email claim not found", ex.Message);
        }

        [Fact]
        public void GetUserEmail_EmptyClaim_ThrowsException()
        {
            var claims = new List<Claim> { new Claim(ClaimTypes.Email, "") };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));

            Assert.Throws<Exception>(() => principal.GetUserEmail());
        }
    }
}
