using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.ViewModels;

namespace SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.Controllers
{
    [Area("TelegramNotifications")]
    [Authorize(Roles = "admin")]
    [Route("api/telegram/settings")]
    public class TelegramSettingsApiController : Controller
    {
        private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository;
        private readonly IMemoryCache _cache;

        public TelegramSettingsApiController(
            IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
            IMemoryCache cache)
        {
            _appSettingRepository = appSettingRepository;
            _cache = cache;
        }

        [HttpGet]
        public IActionResult Get()
        {
            var token = _appSettingRepository.Query()
                .Where(x => x.Id == "TelegramBotToken")
                .Select(x => x.Value)
                .FirstOrDefault();
            return Ok(new TelegramSettingsForm { BotToken = token });
        }

        [HttpPut]
        public async Task<IActionResult> Put([FromBody] TelegramSettingsForm model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var setting = _appSettingRepository.Query().FirstOrDefault(x => x.Id == "TelegramBotToken");
            if (setting != null)
            {
                setting.Value = model.BotToken;
            }
            else
            {
                _appSettingRepository.Add(new AppSetting("TelegramBotToken")
                {
                    Value = model.BotToken,
                    Module = "TelegramNotifications"
                });
            }

            await _appSettingRepository.SaveChangesAsync();
            _cache.Remove("TelegramBotToken");
            return Accepted();
        }
    }
}
