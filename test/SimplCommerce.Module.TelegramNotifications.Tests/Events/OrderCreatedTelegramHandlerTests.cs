using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Orders.Events;
using SimplCommerce.Module.Orders.Models;
using SimplCommerce.Module.TelegramNotifications.Events;
using SimplCommerce.Module.TelegramNotifications.Models;
using SimplCommerce.Module.TelegramNotifications.Services;
using Xunit;

namespace SimplCommerce.Module.TelegramNotifications.Tests.Events
{
    public class OrderCreatedTelegramHandlerTests
    {
        private readonly Mock<IRepository<TelegramUserLink>> _linkRepoMock;
        private readonly Mock<ITelegramNotificationService> _telegramServiceMock;
        private readonly OrderCreatedTelegramHandler _handler;

        public OrderCreatedTelegramHandlerTests()
        {
            _linkRepoMock = new Mock<IRepository<TelegramUserLink>>();
            _telegramServiceMock = new Mock<ITelegramNotificationService>();
            _handler = new OrderCreatedTelegramHandler(_linkRepoMock.Object, _telegramServiceMock.Object);
        }

        [Fact]
        public async Task Handle_WhenNoUserLinkForCustomer_DoesNotSendMessage()
        {
            // Arrange
            _linkRepoMock.Setup(x => x.Query()).Returns(Enumerable.Empty<TelegramUserLink>().AsQueryable());

            var notification = new AfterOrderCreated(new Order { CustomerId = 42 });

            // Act
            await _handler.Handle(notification, CancellationToken.None);

            // Assert
            _telegramServiceMock.Verify(
                x => x.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task Handle_WhenUserLinkExists_SendsMessage()
        {
            // Arrange
            var links = new[]
            {
                new TelegramUserLink { UserId = 42, TelegramChatId = "chat_999" }
            };
            _linkRepoMock.Setup(x => x.Query()).Returns(links.AsQueryable());
            _telegramServiceMock.Setup(x => x.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            var notification = new AfterOrderCreated(new Order { CustomerId = 42 });

            // Act
            await _handler.Handle(notification, CancellationToken.None);

            // Assert
            _telegramServiceMock.Verify(
                x => x.SendMessageAsync("chat_999", It.IsAny<string>()),
                Times.Once);
        }

        [Fact]
        public async Task Handle_WhenUserLinkExists_MessageContainsOrderId()
        {
            // Arrange
            var links = new[]
            {
                new TelegramUserLink { UserId = 42, TelegramChatId = "chat_999" }
            };
            _linkRepoMock.Setup(x => x.Query()).Returns(links.AsQueryable());

            string capturedMessage = null;
            _telegramServiceMock
                .Setup(x => x.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Callback<string, string>((_, msg) => capturedMessage = msg)
                .Returns(Task.CompletedTask);

            var notification = new AfterOrderCreated(new Order { CustomerId = 42 });

            // Act
            await _handler.Handle(notification, CancellationToken.None);

            // Assert
            Assert.NotNull(capturedMessage);
            Assert.Contains("#", capturedMessage);
        }

        [Fact]
        public async Task Handle_WhenCustomerHasNoLink_DoesNotSendToOtherCustomers()
        {
            // Arrange — є зв'язок для іншого юзера (UserId=99), але не для CustomerId=42
            var links = new[]
            {
                new TelegramUserLink { UserId = 99, TelegramChatId = "chat_999" }
            };
            _linkRepoMock.Setup(x => x.Query()).Returns(links.AsQueryable());

            var notification = new AfterOrderCreated(new Order { CustomerId = 42 });

            // Act
            await _handler.Handle(notification, CancellationToken.None);

            // Assert
            _telegramServiceMock.Verify(
                x => x.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }
    }
}
