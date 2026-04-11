using SimplCommerce.Infrastructure.Models;

namespace SimplCommerce.Module.TelegramNotifications.Models
{
    public class TelegramUserLink : EntityBase
    {
        public long UserId { get; set; }

        public string TelegramChatId { get; set; }
    }
}
