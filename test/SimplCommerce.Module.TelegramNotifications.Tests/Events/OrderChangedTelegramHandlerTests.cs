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
    public class OrderChangedTelegramHandlerTests
    {
        private readonly Mock<IRepository<TelegramUserLink>> _linkRepoMock;
        private readonly Mock<ITelegramNotificationService> _telegramServiceMock;
        private readonly OrderChangedTelegramHandler _handler;

        public OrderChangedTelegramHandlerTests()
        {
            _linkRepoMock = new Mock<IRepository<TelegramUserLink>>();
            _telegramServiceMock = new Mock<ITelegramNotificationService>();
            _handler = new OrderChangedTelegramHandler(_linkRepoMock.Object, _telegramServiceMock.Object);
        }

        [Fact]
        public async Task Handle_WhenNoUserLinkForUser_DoesNotSendMessage()
        {
            // Arrange
            _linkRepoMock.Setup(x => x.Query()).Returns(Enumerable.Empty<TelegramUserLink>().AsQueryable());

            var notification = new OrderChanged { OrderId = 1, UserId = 42, OldStatus = OrderStatus.New, NewStatus = OrderStatus.Shipping };

            // Act
            await _handler.Handle(notification, CancellationToken.None);

            // Assert
            _telegramServiceMock.Verify(
                x => x.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task Handle_WhenUserLinkExists_SendsMessageToCorrectChatId()
        {
            // Arrange
            var links = new[]
            {
                new TelegramUserLink { UserId = 42, TelegramChatId = "chat_777" }
            };
            _linkRepoMock.Setup(x => x.Query()).Returns(links.AsQueryable());
            _telegramServiceMock.Setup(x => x.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            var notification = new OrderChanged { OrderId = 5, UserId = 42, OldStatus = OrderStatus.New, NewStatus = OrderStatus.Shipping };

            // Act
            await _handler.Handle(notification, CancellationToken.None);

            // Assert
            _telegramServiceMock.Verify(
                x => x.SendMessageAsync("chat_777", It.IsAny<string>()),
                Times.Once);
        }

        [Fact]
        public async Task Handle_WhenUserLinkExists_MessageContainsOrderId()
        {
            // Arrange
            var links = new[]
            {
                new TelegramUserLink { UserId = 42, TelegramChatId = "chat_777" }
            };
            _linkRepoMock.Setup(x => x.Query()).Returns(links.AsQueryable());

            string capturedMessage = null;
            _telegramServiceMock
                .Setup(x => x.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Callback<string, string>((_, msg) => capturedMessage = msg)
                .Returns(Task.CompletedTask);

            var notification = new OrderChanged { OrderId = 5, UserId = 42, OldStatus = OrderStatus.New, NewStatus = OrderStatus.Shipping };

            // Act
            await _handler.Handle(notification, CancellationToken.None);

            // Assert
            Assert.NotNull(capturedMessage);
            Assert.Contains("#5", capturedMessage);
        }

        [Fact]
        public async Task Handle_WhenUserLinkExists_MessageContainsBothStatuses()
        {
            // Arrange
            var links = new[]
            {
                new TelegramUserLink { UserId = 42, TelegramChatId = "chat_777" }
            };
            _linkRepoMock.Setup(x => x.Query()).Returns(links.AsQueryable());

            string capturedMessage = null;
            _telegramServiceMock
                .Setup(x => x.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Callback<string, string>((_, msg) => capturedMessage = msg)
                .Returns(Task.CompletedTask);

            var notification = new OrderChanged
            {
                OrderId = 5,
                UserId = 42,
                OldStatus = OrderStatus.New,
                NewStatus = OrderStatus.Shipping
            };

            // Act
            await _handler.Handle(notification, CancellationToken.None);

            // Assert
            Assert.Contains(OrderStatus.New.ToString(), capturedMessage);
            Assert.Contains(OrderStatus.Shipping.ToString(), capturedMessage);
        }
    }
}
