using System.Threading.Tasks;
using SimplCommerce.Module.Core.Services;
using Telegram.Bot;

namespace SimplCommerce.Module.TelegramNotifications.Services
{
    public class TelegramNotificationService : ITelegramNotificationService
    {
        private readonly ISettingService _settingService;

        public TelegramNotificationService(ISettingService settingService)
        {
            _settingService = settingService;
        }

        public async Task SendMessageAsync(string chatId, string message)
        {
            var token = await _settingService.GetSettingValueAsync("TelegramBotToken");
            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            var botClient = new TelegramBotClient(token);
            await botClient.SendMessage(chatId, message);
        }
    }
}
