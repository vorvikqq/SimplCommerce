using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.TelegramNotifications.Models;
using Telegram.Bot;

namespace SimplCommerce.Module.TelegramNotifications.Services
{
    public class TelegramPollingService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private int _offset = 0;

        public TelegramPollingService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PollAsync(stoppingToken);
                }
                catch (Exception)
                {
                    // ignore transient errors (network, invalid token), keep polling
                }

                await Task.Delay(3000, stoppingToken);
            }
        }

        private async Task PollAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var appSettingRepo = scope.ServiceProvider.GetRequiredService<IRepositoryWithTypedId<AppSetting, string>>();
            var token = appSettingRepo.Query()
                .Where(x => x.Id == "TelegramBotToken")
                .Select(x => x.Value)
                .FirstOrDefault();
            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            var bot = new TelegramBotClient(token);
            var updates = await bot.GetUpdates(offset: _offset, cancellationToken: ct);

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

        private async Task HandleStartAsync(Telegram.Bot.Types.Update update, TelegramBotClient bot, IServiceScope scope, CancellationToken ct)
        {
            var chatId = update.Message.Chat.Id.ToString();
            var parts = update.Message.Text.Split(' ', 2);

            if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
            {
                await bot.SendMessage(chatId,
                    "Для прив'язки акаунту надішліть:\n/start <ваш email>",
                    cancellationToken: ct);
                return;
            }

            var email = parts[1].Trim();

            var userRepo = scope.ServiceProvider.GetRequiredService<IRepositoryWithTypedId<User, long>>();
            var user = userRepo.Query().FirstOrDefault(u => u.Email == email);

            if (user == null)
            {
                await bot.SendMessage(chatId,
                    "Користувача з таким email не знайдено.",
                    cancellationToken: ct);
                return;
            }

            var linkRepo = scope.ServiceProvider.GetRequiredService<IRepository<TelegramUserLink>>();
            var existing = linkRepo.Query().FirstOrDefault(x => x.UserId == user.Id);
            if (existing != null)
            {
                existing.TelegramChatId = chatId;
            }
            else
            {
                linkRepo.Add(new TelegramUserLink { UserId = user.Id, TelegramChatId = chatId });
            }

            await linkRepo.SaveChangesAsync();

            await bot.SendMessage(chatId,
                $"Акаунт {user.FullName} успішно прив'язано! Тепер ви отримуватимете сповіщення про замовлення.",
                cancellationToken: ct);
        }
    }
}
