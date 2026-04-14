using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.Controllers;
using SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.ViewModels;
using Xunit;

namespace SimplCommerce.Module.TelegramNotifications.Tests.Controllers
{
    public class TelegramSettingsApiControllerTests
    {
        private readonly Mock<IRepositoryWithTypedId<AppSetting, string>> _appSettingRepoMock;
        private readonly TelegramSettingsApiController _controller;

        public TelegramSettingsApiControllerTests()
        {
            _appSettingRepoMock = new Mock<IRepositoryWithTypedId<AppSetting, string>>();
            _controller = new TelegramSettingsApiController(_appSettingRepoMock.Object);
        }

        [Fact]
        public void Get_WhenTokenExists_ReturnsBotToken()
        {
            // Arrange
            var settings = new[] { new AppSetting("TelegramBotToken") { Value = "my-secret-token" } };
            _appSettingRepoMock.Setup(x => x.Query()).Returns(settings.AsQueryable());

            // Act
            var result = _controller.Get() as OkObjectResult;

            // Assert
            Assert.NotNull(result);
            var form = result.Value as TelegramSettingsForm;
            Assert.Equal("my-secret-token", form.BotToken);
        }

        [Fact]
        public void Get_WhenSettingNotFound_ReturnsNullToken()
        {
            // Arrange
            _appSettingRepoMock.Setup(x => x.Query()).Returns(Enumerable.Empty<AppSetting>().AsQueryable());

            // Act
            var result = _controller.Get() as OkObjectResult;

            // Assert
            Assert.NotNull(result);
            var form = result.Value as TelegramSettingsForm;
            Assert.Null(form.BotToken);
        }

        [Fact]
        public async Task Put_WhenSettingExists_UpdatesValueAndReturnsAccepted()
        {
            // Arrange
            var existing = new AppSetting("TelegramBotToken") { Value = "old-token" };
            _appSettingRepoMock.Setup(x => x.Query()).Returns(new[] { existing }.AsQueryable());
            _appSettingRepoMock.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);

            var model = new TelegramSettingsForm { BotToken = "new-token" };

            // Act
            var result = await _controller.Put(model);

            // Assert
            Assert.IsType<AcceptedResult>(result);
            Assert.Equal("new-token", existing.Value);
        }

        [Fact]
        public async Task Put_WhenSettingNotFound_CreatesNewSettingAndReturnsAccepted()
        {
            // Arrange
            _appSettingRepoMock.Setup(x => x.Query()).Returns(Enumerable.Empty<AppSetting>().AsQueryable());
            _appSettingRepoMock.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);

            AppSetting addedSetting = null;
            _appSettingRepoMock.Setup(x => x.Add(It.IsAny<AppSetting>()))
                .Callback<AppSetting>(s => addedSetting = s);

            var model = new TelegramSettingsForm { BotToken = "brand-new-token" };

            // Act
            var result = await _controller.Put(model);

            // Assert
            Assert.IsType<AcceptedResult>(result);
            Assert.NotNull(addedSetting);
            Assert.Equal("TelegramBotToken", addedSetting.Id);
            Assert.Equal("brand-new-token", addedSetting.Value);
        }

        [Fact]
        public async Task Put_WhenModelIsInvalid_ReturnsBadRequest()
        {
            // Arrange
            _controller.ModelState.AddModelError("BotToken", "Required");
            var model = new TelegramSettingsForm { BotToken = null };

            // Act
            var result = await _controller.Put(model);

            // Assert
            Assert.IsType<BadRequestObjectResult>(result);
        }
    }
}
