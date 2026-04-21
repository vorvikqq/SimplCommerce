using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.TelegramNotifications.Models;
using Telegram.Bot;
using Telegram.Bot.Exceptions;

namespace SimplCommerce.Module.TelegramNotifications.Services
{
    public class TelegramPollingService : BackgroundService
    {
        private const string TokenCacheKey = "TelegramBotToken";
        private static readonly TimeSpan TokenCacheDuration = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IMemoryCache _cache;
        private readonly IHttpClientFactory _httpClientFactory;
        private int _offset = 0;

        public TelegramPollingService(
            IServiceScopeFactory scopeFactory,
            IMemoryCache cache,
            IHttpClientFactory httpClientFactory)
        {
            _scopeFactory = scopeFactory;
            _cache = cache;
            _httpClientFactory = httpClientFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PollAsync(stoppingToken);
                }
                catch (ApiRequestException ex) when (ex.ErrorCode == 401)
                {
                    // Token is invalid or revoked — evict cache so next iteration re-reads from DB
                    _cache.Remove(TokenCacheKey);
                }
                catch (Exception)
                {
                    // ignore other transient errors (network, timeout), keep polling
                }

                await Task.Delay(3000, stoppingToken);
            }
        }

        private async Task PollAsync(CancellationToken ct)
        {
            var token = GetCachedToken();
            if (token == null)
            {
                return;
            }

            var httpClient = _httpClientFactory.CreateClient("TelegramBot");
            var bot = new TelegramBotClient(token, httpClient);
            var updates = await bot.GetUpdates(offset: _offset, cancellationToken: ct);

            if (updates.Length == 0)
            {
                return;
            }

            using var scope = _scopeFactory.CreateScope();
            foreach (var update in updates)
            {
                _offset = update.Id + 1;

                var text = update.Message?.Text;
                if (text == null)
                {
                    continue;
                }

                if (text.StartsWith("/start"))
                {
                    await HandleStartAsync(update, bot, scope, ct);
                }
            }
        }

        private string GetCachedToken()
        {
            if (_cache.TryGetValue(TokenCacheKey, out string token))
            {
                return token;
            }

            using var scope = _scopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IRepositoryWithTypedId<AppSetting, string>>();
            token = repo.Query()
                .Where(x => x.Id == TokenCacheKey)
                .Select(x => x.Value)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            _cache.Set(TokenCacheKey, token, TokenCacheDuration);
            return token;
        }

        private async Task HandleStartAsync(Telegram.Bot.Types.Update update, TelegramBotClient bot, IServiceScope scope, CancellationToken ct)
        {
            var chatId = update.Message.Chat.Id.ToString();
            var parts = update.Message.Text.Split(' ', 2);

            if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
            {
                await bot.SendMessage(chatId,
                    "Для прив'язки акаунту:\n1. Увійдіть на сайт\n2. У профілі натисніть «Прив'язати Telegram»\n3. Надішліть боту отриманий код командою /start <код>",
                    cancellationToken: ct);
                return;
            }

            var code = parts[1].Trim();
            var cacheKey = $"TelegramLinkCode:{code}";

            if (!_cache.TryGetValue(cacheKey, out long userId))
            {
                await bot.SendMessage(chatId,
                    "Код недійсний або термін його дії вичерпано. Згенеруйте новий у профілі на сайті.",
                    cancellationToken: ct);
                return;
            }

            _cache.Remove(cacheKey);
            _cache.Remove($"TelegramLinkUser:{userId}");

            var userRepo = scope.ServiceProvider.GetRequiredService<IRepositoryWithTypedId<User, long>>();
            var user = userRepo.Query().FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                return;
            }

            var linkRepo = scope.ServiceProvider.GetRequiredService<IRepository<TelegramUserLink>>();
            var existing = linkRepo.Query().FirstOrDefault(x => x.UserId == userId);
            if (existing != null)
            {
                existing.TelegramChatId = chatId;
            }
            else
            {
                linkRepo.Add(new TelegramUserLink { UserId = userId, TelegramChatId = chatId });
            }

            await linkRepo.SaveChangesAsync();

            await bot.SendMessage(chatId,
                $"Акаунт {user.FullName} успішно прив'язано! Тепер ви отримуватимете сповіщення про замовлення.",
                cancellationToken: ct);
        }
    }
}
