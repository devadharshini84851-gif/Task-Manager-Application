using task_manager_api_backend.DTOs.Common;

namespace TaskManagerApiBackend.Tests.DTOs
{
    public class PagedResultTests
    {
        [Fact]
        public void TotalPages_EvenDivision_ReturnsCorrect()
        {
            var result = new PagedResult<string> { TotalCount = 20, PageSize = 10 };

            Assert.Equal(2, result.TotalPages);
        }

        [Fact]
        public void TotalPages_UnevenDivision_RoundsUp()
        {
            var result = new PagedResult<string> { TotalCount = 21, PageSize = 10 };

            Assert.Equal(3, result.TotalPages);
        }

        [Fact]
        public void TotalPages_ZeroItems_ReturnsZero()
        {
            var result = new PagedResult<string> { TotalCount = 0, PageSize = 10 };

            Assert.Equal(0, result.TotalPages);
        }

        [Fact]
        public void TotalPages_SinglePage_ReturnsOne()
        {
            var result = new PagedResult<string> { TotalCount = 5, PageSize = 10 };

            Assert.Equal(1, result.TotalPages);
        }

        [Fact]
        public void Items_DefaultsToEmptyList()
        {
            var result = new PagedResult<int>();

            Assert.NotNull(result.Items);
            Assert.Empty(result.Items);
        }
    }
}
