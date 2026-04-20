using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using SimplCommerce.Infrastructure;
using SimplCommerce.Infrastructure.Modules;
using SimplCommerce.Module.Orders.Events;
using SimplCommerce.Module.TelegramNotifications.Events;
using SimplCommerce.Module.TelegramNotifications.Services;

namespace SimplCommerce.Module.TelegramNotifications
{
    public class ModuleInitializer : IModuleInitializer
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddMemoryCache();
            services.AddHttpClient("TelegramBot");
            services.AddTransient<ITelegramNotificationService, TelegramNotificationService>();
            services.AddTransient<INotificationHandler<AfterOrderCreated>, OrderCreatedTelegramHandler>();
            services.AddTransient<INotificationHandler<OrderChanged>, OrderChangedTelegramHandler>();
            services.AddHostedService<TelegramPollingService>();

            GlobalConfiguration.RegisterAngularModule("simplAdmin.telegramNotifications");
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
        }
    }
}
