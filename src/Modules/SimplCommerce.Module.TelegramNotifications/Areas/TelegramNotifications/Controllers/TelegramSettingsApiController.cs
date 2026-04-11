using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimplCommerce.Module.Core.Services;
using SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.ViewModels;

namespace SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.Controllers
{
    [Area("TelegramNotifications")]
    [Authorize(Roles = "admin")]
    [Route("api/telegram/settings")]
    public class TelegramSettingsApiController : Controller
    {
        private readonly ISettingService _settingService;

        public TelegramSettingsApiController(ISettingService settingService)
        {
            _settingService = settingService;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var token = await _settingService.GetSettingValueAsync("TelegramBotToken");
            return Ok(new TelegramSettingsForm { BotToken = token });
        }

        [HttpPut]
        public async Task<IActionResult> Put([FromBody] TelegramSettingsForm model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await _settingService.UpdateSettingAsync("TelegramBotToken", model.BotToken);
            return Accepted();
        }
    }
}
