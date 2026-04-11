using System.ComponentModel.DataAnnotations;

namespace SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.ViewModels
{
    public class TelegramUserLinkForm
    {
        [Required]
        public long UserId { get; set; }

        [Required]
        public string TelegramChatId { get; set; }
    }
}
