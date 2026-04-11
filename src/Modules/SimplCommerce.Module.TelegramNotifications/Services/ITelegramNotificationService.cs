using System.Threading.Tasks;

namespace SimplCommerce.Module.TelegramNotifications.Services
{
    public interface ITelegramNotificationService
    {
        Task SendMessageAsync(string chatId, string message);
    }
}
