using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Orders.Events;
using SimplCommerce.Module.TelegramNotifications.Models;
using SimplCommerce.Module.TelegramNotifications.Services;

namespace SimplCommerce.Module.TelegramNotifications.Events
{
    public class OrderCreatedTelegramHandler : INotificationHandler<AfterOrderCreated>
    {
        private readonly IRepository<TelegramUserLink> _linkRepository;
        private readonly ITelegramNotificationService _telegramService;
        private readonly ILogger<OrderCreatedTelegramHandler> _logger;

        public OrderCreatedTelegramHandler(
            IRepository<TelegramUserLink> linkRepository,
            ITelegramNotificationService telegramService,
            ILogger<OrderCreatedTelegramHandler> logger)
        {
            _linkRepository = linkRepository;
            _telegramService = telegramService;
            _logger = logger;
        }

        public async Task Handle(AfterOrderCreated notification, CancellationToken cancellationToken)
        {
            try
            {
                var customerId = notification.Order.CustomerId;
                var link = _linkRepository.Query().FirstOrDefault(x => x.UserId == customerId);

                if (link == null)
                {
                    return;
                }

                var message = $"Ваше замовлення #{notification.Order.Id} успішно створено! Дякуємо за покупку.";
                await _telegramService.SendMessageAsync(link.TelegramChatId, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to handle AfterOrderCreated Telegram notification for order {OrderId}.", notification.Order.Id);
            }
        }
    }
}
