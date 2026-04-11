using System.Linq;
using System.Threading.Tasks;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using Telegram.Bot;

namespace SimplCommerce.Module.TelegramNotifications.Services
{
    public class TelegramNotificationService : ITelegramNotificationService
    {
        private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository;

        public TelegramNotificationService(IRepositoryWithTypedId<AppSetting, string> appSettingRepository)
        {
            _appSettingRepository = appSettingRepository;
        }

        public async Task SendMessageAsync(string chatId, string message)
        {
            var token = _appSettingRepository.Query()
                .Where(x => x.Id == "TelegramBotToken")
                .Select(x => x.Value)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            var botClient = new TelegramBotClient(token);
            await botClient.SendMessage(chatId, message);
        }
    }
}
