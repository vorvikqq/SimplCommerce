using Microsoft.EntityFrameworkCore;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.TelegramNotifications.Models;

namespace SimplCommerce.Module.TelegramNotifications.Data
{
    public class TelegramNotificationsCustomModelBuilder : ICustomModelBuilder
    {
        public void Build(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TelegramUserLink>(b =>
            {
                b.ToTable("TelegramNotifications_UserLink");
                b.HasIndex(x => x.UserId).IsUnique();
            });

            modelBuilder.Entity<AppSetting>().HasData(
                new AppSetting("TelegramBotToken")
                {
                    Module = "TelegramNotifications",
                    IsVisibleInCommonSettingPage = false,
                    Value = ""
                }
            );
        }
    }
}
