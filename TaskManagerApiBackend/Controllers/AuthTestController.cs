using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace task_manager_api_backend.Controllers
{
    [ApiController]
    [Route("api/test")]
    public class AuthTestController : ControllerBase
    {
        [HttpGet("hash-admin")]
        public IActionResult GetHashAdmin()
        {
            var hash = BCrypt.Net.BCrypt.HashPassword("admin@123");
            return Ok(hash);
        }
        [HttpGet("hash-creator")]
        public IActionResult GetHashCreator()
        {
            var hash = BCrypt.Net.BCrypt.HashPassword("creator@123");
            return Ok(hash);
        }
        [HttpGet("hash-assignee")]
        public IActionResult GetHashAssignee()
        {
            var hash = BCrypt.Net.BCrypt.HashPassword("assignee@123");
            return Ok(hash);
        }
    }
}
