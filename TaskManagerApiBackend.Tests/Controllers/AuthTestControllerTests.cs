using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using task_manager_api_backend.Controllers;

namespace TaskManagerApiBackend.Tests.Controllers
{
    public class AuthTestControllerTests
    {
        private readonly AuthTestController _controller;

        public AuthTestControllerTests()
        {
            _controller = new AuthTestController();
        }

        [Fact]
        public void GetHashAdmin_ReturnsOkWithHash()
        {
            var result = _controller.GetHashAdmin();

            var ok = Assert.IsType<OkObjectResult>(result);
            var hash = Assert.IsType<string>(ok.Value);
            Assert.StartsWith("$2a$", hash);
            Assert.True(BCrypt.Net.BCrypt.Verify("admin@123", hash));
        }

        [Fact]
        public void GetHashCreator_ReturnsOkWithHash()
        {
            var result = _controller.GetHashCreator();

            var ok = Assert.IsType<OkObjectResult>(result);
            var hash = Assert.IsType<string>(ok.Value);
            Assert.True(BCrypt.Net.BCrypt.Verify("creator@123", hash));
        }

        [Fact]
        public void GetHashAssignee_ReturnsOkWithHash()
        {
            var result = _controller.GetHashAssignee();

            var ok = Assert.IsType<OkObjectResult>(result);
            var hash = Assert.IsType<string>(ok.Value);
            Assert.True(BCrypt.Net.BCrypt.Verify("assignee@123", hash));
        }
    }
}
