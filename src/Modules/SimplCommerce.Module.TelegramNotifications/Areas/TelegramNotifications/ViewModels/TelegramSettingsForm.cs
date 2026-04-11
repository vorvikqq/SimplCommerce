using System.ComponentModel.DataAnnotations;

namespace SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.ViewModels
{
    public class TelegramSettingsForm
    {
        [Required]
        public string BotToken { get; set; }
    }
}
