using System.Security.Claims;

namespace TaskManagerApiBackend.Tests.Helpers
{
    public static class ClaimsPrincipalHelper
    {
        public static ClaimsPrincipal Create(int userId, string role, string email = "test@test.com")
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, role),
                new Claim(ClaimTypes.Email, email)
            };
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        }
    }
}
