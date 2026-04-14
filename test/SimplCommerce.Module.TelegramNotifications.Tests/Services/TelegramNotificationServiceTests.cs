using System.Linq;
using System.Threading.Tasks;
using Moq;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.TelegramNotifications.Services;
using Xunit;

namespace SimplCommerce.Module.TelegramNotifications.Tests.Services
{
    public class TelegramNotificationServiceTests
    {
        private readonly Mock<IRepositoryWithTypedId<AppSetting, string>> _appSettingRepoMock;
        private readonly TelegramNotificationService _service;

        public TelegramNotificationServiceTests()
        {
            _appSettingRepoMock = new Mock<IRepositoryWithTypedId<AppSetting, string>>();
            _service = new TelegramNotificationService(_appSettingRepoMock.Object);
        }

        [Fact]
        public async Task SendMessageAsync_WhenTokenIsEmpty_ReturnsWithoutError()
        {
            // Arrange
            var settings = new[] { new AppSetting("TelegramBotToken") { Value = "" } };
            _appSettingRepoMock.Setup(x => x.Query()).Returns(settings.AsQueryable());

            // Act & Assert — не має кидати виняток
            await _service.SendMessageAsync("123456", "test message");
        }

        [Fact]
        public async Task SendMessageAsync_WhenTokenNotFound_ReturnsWithoutError()
        {
            // Arrange — таблиця AppSetting порожня
            _appSettingRepoMock.Setup(x => x.Query()).Returns(Enumerable.Empty<AppSetting>().AsQueryable());

            // Act & Assert — не має кидати виняток
            await _service.SendMessageAsync("123456", "test message");
        }

        [Fact]
        public async Task SendMessageAsync_WhenTokenIsWhitespace_ReturnsWithoutError()
        {
            // Arrange
            var settings = new[] { new AppSetting("TelegramBotToken") { Value = "   " } };
            _appSettingRepoMock.Setup(x => x.Query()).Returns(settings.AsQueryable());

            // Act & Assert
            await _service.SendMessageAsync("123456", "test message");
        }
    }
}
