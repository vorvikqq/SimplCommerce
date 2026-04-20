using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using Telegram.Bot;

namespace SimplCommerce.Module.TelegramNotifications.Services
{
    public class TelegramNotificationService : ITelegramNotificationService
    {
        private const string TokenCacheKey = "TelegramBotToken";
        private static readonly TimeSpan TokenCacheDuration = TimeSpan.FromMinutes(5);

        private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;
        private readonly ILogger<TelegramNotificationService> _logger;

        public TelegramNotificationService(
            IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache,
            ILogger<TelegramNotificationService> logger)
        {
            _appSettingRepository = appSettingRepository;
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _logger = logger;
        }

        public async Task SendMessageAsync(string chatId, string message)
        {
            var botClient = GetBotClient();

            if (botClient == null)
            {
                _logger.LogWarning("Skipping notification for chat {ChatId}.", chatId);
                return;
            }

            try
            {
                await botClient.SendMessage(chatId, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send Telegram message to chat {ChatId}.", chatId);
            }
        }

        private TelegramBotClient GetBotClient()
        {
            if (!_cache.TryGetValue(TokenCacheKey, out string token))
            {
                token = _appSettingRepository.Query()
                    .Where(x => x.Id == TokenCacheKey)
                    .Select(x => x.Value)
                    .FirstOrDefault();

                if (string.IsNullOrWhiteSpace(token))
                {
                    _logger.LogWarning("Telegram bot token is not configured.");
                    return null;
                }

                _cache.Set(TokenCacheKey, token, TokenCacheDuration);
            }

            var httpClient = _httpClientFactory.CreateClient("TelegramBot");
            return new TelegramBotClient(token!, httpClient);
        }
    }
}
