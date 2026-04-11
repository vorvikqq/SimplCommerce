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
    public class OrderCreatedTelegramHandler : INotificationHandler<AfterOrderCreated>
    {
        private readonly IRepository<TelegramUserLink> _linkRepository;
        private readonly ITelegramNotificationService _telegramService;

        public OrderCreatedTelegramHandler(
            IRepository<TelegramUserLink> linkRepository,
            ITelegramNotificationService telegramService)
        {
            _linkRepository = linkRepository;
            _telegramService = telegramService;
        }

        public async Task Handle(AfterOrderCreated notification, CancellationToken cancellationToken)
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
    }
}
