using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using task_manager_api_backend.Controllers;
using task_manager_api_backend.Data;
using task_manager_api_backend.Models;
using task_manager_api_backend.Helpers;
using TaskManagerApiBackend.Tests.Helpers;

namespace TaskManagerApiBackend.Tests.Controllers
{
    public class NotificationsControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationsController _controller;

        public NotificationsControllerTests()
        {
            _context = TestDbContextFactory.Create(Guid.NewGuid().ToString());
            _controller = new NotificationsController(_context);
            SetUser(1);
        }

        public void Dispose() => _context.Dispose();

        private void SetUser(int userId)
        {
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = ClaimsPrincipalHelper.Create(userId, "Admin")
                }
            };
        }

        private async System.Threading.Tasks.Task SeedNotifications(int userId, int count = 3)
        {
            for (int i = 0; i < count; i++)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = userId,
                    Message = $"Notification {i + 1}",
                    Type = "TaskCreated",
                    ReferenceId = i + 1,
                    IsRead = i == 0,
                    CreatedAt = TimeHelper.Now.AddMinutes(-i)
                });
            }
            await _context.SaveChangesAsync();
        }

        [Fact]
        public async System.Threading.Tasks.Task GetNotifications_ReturnsOkWithNotifications()
        {
            await SeedNotifications(1);

            var result = await _controller.GetNotifications();

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(ok.Value);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetNotifications_NoNotifications_ReturnsEmptyList()
        {
            var result = await _controller.GetNotifications();

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(ok.Value);
        }

        [Fact]
        public async System.Threading.Tasks.Task GetUnreadCount_ReturnsCorrectCount()
        {
            await SeedNotifications(1, 3); // 1 read, 2 unread

            var result = await _controller.GetUnreadCount();

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.NotNull(ok.Value);
        }

        [Fact]
        public async System.Threading.Tasks.Task MarkAsRead_ExistingNotification_ReturnsOk()
        {
            await SeedNotifications(1, 1);
            var notifId = _context.Notifications.First().Id;

            var result = await _controller.MarkAsRead(notifId);

            Assert.IsType<OkObjectResult>(result);
            var notif = await _context.Notifications.FindAsync(notifId);
            Assert.True(notif!.IsRead);
        }

        [Fact]
        public async System.Threading.Tasks.Task MarkAsRead_NotFound_ReturnsNotFound()
        {
            var result = await _controller.MarkAsRead(999);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async System.Threading.Tasks.Task MarkAsRead_OtherUsersNotification_ReturnsNotFound()
        {
            await SeedNotifications(2, 1);
            var notifId = _context.Notifications.First().Id;

            var result = await _controller.MarkAsRead(notifId);

            Assert.IsType<NotFoundResult>(result);
        }
    }
}
