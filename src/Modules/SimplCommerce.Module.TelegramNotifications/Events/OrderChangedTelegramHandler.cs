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
    public class OrderChangedTelegramHandler : INotificationHandler<OrderChanged>
    {
        private readonly IRepository<TelegramUserLink> _linkRepository;
        private readonly ITelegramNotificationService _telegramService;
        private readonly ILogger<OrderChangedTelegramHandler> _logger;

        public OrderChangedTelegramHandler(
            IRepository<TelegramUserLink> linkRepository,
            ITelegramNotificationService telegramService,
            ILogger<OrderChangedTelegramHandler> logger)
        {
            _linkRepository = linkRepository;
            _telegramService = telegramService;
            _logger = logger;
        }

        public async Task Handle(OrderChanged notification, CancellationToken cancellationToken)
        {
            try
            {
                var customerId = notification.Order.CustomerId;
                var link = _linkRepository.Query().FirstOrDefault(x => x.UserId == customerId);

                if (link == null)
                {
                    return;
                }

                var message = $"Статус вашого замовлення #{notification.OrderId} змінено: {notification.OldStatus} → {notification.NewStatus}.";
                await _telegramService.SendMessageAsync(link.TelegramChatId, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to handle OrderChanged Telegram notification for order {OrderId}.", notification.OrderId);
            }
        }
    }
}
