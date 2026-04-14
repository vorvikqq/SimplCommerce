using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.Controllers;
using SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.ViewModels;
using SimplCommerce.Module.TelegramNotifications.Models;
using Xunit;

namespace SimplCommerce.Module.TelegramNotifications.Tests.Controllers
{
    public class TelegramUserLinkApiControllerTests
    {
        private readonly Mock<IRepository<TelegramUserLink>> _linkRepoMock;
        private readonly Mock<IRepositoryWithTypedId<User, long>> _userRepoMock;
        private readonly TelegramUserLinkApiController _controller;

        public TelegramUserLinkApiControllerTests()
        {
            _linkRepoMock = new Mock<IRepository<TelegramUserLink>>();
            _userRepoMock = new Mock<IRepositoryWithTypedId<User, long>>();
            _controller = new TelegramUserLinkApiController(_linkRepoMock.Object, _userRepoMock.Object);
        }

        [Fact]
        public void GetAll_ReturnsAllLinksWithUserInfo()
        {
            // Arrange
            var links = new[]
            {
                new TelegramUserLink { UserId = 10, TelegramChatId = "chat_10" },
                new TelegramUserLink { UserId = 20, TelegramChatId = "chat_20" }
            };
            var users = new[]
            {
                new User { Id = 10, FullName = "John Doe", Email = "john@example.com" },
                new User { Id = 20, FullName = "Jane Doe", Email = "jane@example.com" }
            };

            _linkRepoMock.Setup(x => x.Query()).Returns(links.AsQueryable());
            _userRepoMock.Setup(x => x.Query()).Returns(users.AsQueryable());

            // Act
            var result = _controller.GetAll() as OkObjectResult;

            // Assert
            Assert.NotNull(result);
            var list = result.Value as System.Collections.IEnumerable;
            Assert.NotNull(list);
            Assert.Equal(2, list.Cast<object>().Count());
        }

        [Fact]
        public void GetAll_WhenNoLinks_ReturnsEmptyList()
        {
            // Arrange
            _linkRepoMock.Setup(x => x.Query()).Returns(Enumerable.Empty<TelegramUserLink>().AsQueryable());
            _userRepoMock.Setup(x => x.Query()).Returns(Enumerable.Empty<User>().AsQueryable());

            // Act
            var result = _controller.GetAll() as OkObjectResult;

            // Assert
            Assert.NotNull(result);
            var list = result.Value as System.Collections.IEnumerable;
            Assert.Empty(list.Cast<object>());
        }

        [Fact]
        public async Task Post_WhenLinkDoesNotExist_CreatesNewLink()
        {
            // Arrange
            _linkRepoMock.Setup(x => x.Query()).Returns(Enumerable.Empty<TelegramUserLink>().AsQueryable());
            _linkRepoMock.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);

            TelegramUserLink addedLink = null;
            _linkRepoMock.Setup(x => x.Add(It.IsAny<TelegramUserLink>()))
                .Callback<TelegramUserLink>(l => addedLink = l);

            var model = new TelegramUserLinkForm { UserId = 5, TelegramChatId = "chat_5" };

            // Act
            var result = await _controller.Post(model);

            // Assert
            Assert.IsType<OkResult>(result);
            Assert.NotNull(addedLink);
            Assert.Equal(5, addedLink.UserId);
            Assert.Equal("chat_5", addedLink.TelegramChatId);
        }

        [Fact]
        public async Task Post_WhenLinkExists_UpdatesChatId()
        {
            // Arrange
            var existing = new TelegramUserLink { UserId = 5, TelegramChatId = "old_chat" };
            _linkRepoMock.Setup(x => x.Query()).Returns(new[] { existing }.AsQueryable());
            _linkRepoMock.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);

            var model = new TelegramUserLinkForm { UserId = 5, TelegramChatId = "new_chat" };

            // Act
            var result = await _controller.Post(model);

            // Assert
            Assert.IsType<OkResult>(result);
            Assert.Equal("new_chat", existing.TelegramChatId);
            _linkRepoMock.Verify(x => x.Add(It.IsAny<TelegramUserLink>()), Times.Never);
        }

        [Fact]
        public async Task Delete_WhenLinkExists_RemovesLink()
        {
            // Arrange
            var existing = new TelegramUserLink { UserId = 5, TelegramChatId = "chat_5" };
            _linkRepoMock.Setup(x => x.Query()).Returns(new[] { existing }.AsQueryable());
            _linkRepoMock.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);

            // Act
            var result = await _controller.Delete(5);

            // Assert
            Assert.IsType<NoContentResult>(result);
            _linkRepoMock.Verify(x => x.Remove(existing), Times.Once);
        }

        [Fact]
        public async Task Delete_WhenLinkNotFound_ReturnsNotFound()
        {
            // Arrange
            _linkRepoMock.Setup(x => x.Query()).Returns(Enumerable.Empty<TelegramUserLink>().AsQueryable());

            // Act
            var result = await _controller.Delete(99);

            // Assert
            Assert.IsType<NotFoundResult>(result);
            _linkRepoMock.Verify(x => x.Remove(It.IsAny<TelegramUserLink>()), Times.Never);
        }

        [Fact]
        public async Task Post_WhenModelIsInvalid_ReturnsBadRequest()
        {
            // Arrange
            _controller.ModelState.AddModelError("UserId", "Required");
            var model = new TelegramUserLinkForm();

            // Act
            var result = await _controller.Post(model);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }
    }
}
