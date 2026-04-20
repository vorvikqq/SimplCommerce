using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using Telegram.Bot;

namespace SimplCommerce.Module.TelegramNotifications.Services
{
    public class TelegramNotificationService : ITelegramNotificationService
    {
        private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository;
        private readonly ILogger<TelegramNotificationService> _logger;

        public TelegramNotificationService(
            IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
            ILogger<TelegramNotificationService> logger)
        {
            _appSettingRepository = appSettingRepository;
            _logger = logger;
        }

        public async Task SendMessageAsync(string chatId, string message)
        {
            var token = _appSettingRepository.Query()
                .Where(x => x.Id == "TelegramBotToken")
                .Select(x => x.Value)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(token))
            {
                _logger.LogWarning("Telegram bot token is not configured. Skipping notification for chat {ChatId}.", chatId);
                return;
            }

            try
            {
                var botClient = new TelegramBotClient(token);
                await botClient.SendMessage(chatId, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send Telegram message to chat {ChatId}.", chatId);
            }
        }
    }
}
