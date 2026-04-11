using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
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

        public OrderChangedTelegramHandler(
            IRepository<TelegramUserLink> linkRepository,
            ITelegramNotificationService telegramService)
        {
            _linkRepository = linkRepository;
            _telegramService = telegramService;
        }

        public async Task Handle(OrderChanged notification, CancellationToken cancellationToken)
        {
            var link = _linkRepository.Query().FirstOrDefault(x => x.UserId == notification.UserId);

            if (link == null)
            {
                return;
            }

            var message = $"Статус вашого замовлення #{notification.OrderId} змінено: {notification.OldStatus} → {notification.NewStatus}.";
            await _telegramService.SendMessageAsync(link.TelegramChatId, message);
        }
    }
}
