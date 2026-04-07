using System.Runtime.CompilerServices;
using System.Security.Claims;
using task_manager_api_backend.Enums;

namespace task_manager_api_backend.Extensions
{
    public static class UserExtension
    {
        public static int GetUserId(this ClaimsPrincipal user)
        {
            var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) throw new Exception("User Id claim not found");
            return int.Parse(userId!);
        }
        public static string GetUserRole(this ClaimsPrincipal user)
        {
            var userRole = user.FindFirst(ClaimTypes.Role)?.Value;
            if (string.IsNullOrEmpty(userRole)) throw new Exception("User Role claim not found");
            return userRole;
        }
        public static string GetUserEmail(this ClaimsPrincipal user)
        {
            var userEmail = user.FindFirst(ClaimTypes.Email)?.Value;
            if (string.IsNullOrEmpty(userEmail)) throw new Exception("User Email claim not found");
            return userEmail;
        }
    }
}
