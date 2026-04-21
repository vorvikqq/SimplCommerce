using System;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.TelegramNotifications.Models;
using Telegram.Bot;

namespace SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.Controllers
{
    [Area("TelegramNotifications")]
    [Authorize]
    [Route("api/telegram/link-code")]
    public class TelegramLinkApiController : Controller
    {
        private const string TokenCacheKey = "TelegramBotToken";
        private const string UsernameCacheKey = "TelegramBotUsername";
        private static readonly TimeSpan CodeExpiry = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan UsernameCacheExpiry = TimeSpan.FromHours(1);
        private static readonly TimeSpan TokenCacheExpiry = TimeSpan.FromMinutes(5);

        private readonly IRepositoryWithTypedId<AppSetting, string> _appSettingRepository;
        private readonly IRepository<TelegramUserLink> _linkRepository;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;
        private readonly UserManager<User> _userManager;

        public TelegramLinkApiController(
            IRepositoryWithTypedId<AppSetting, string> appSettingRepository,
            IRepository<TelegramUserLink> linkRepository,
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache,
            UserManager<User> userManager)
        {
            _appSettingRepository = appSettingRepository;
            _linkRepository = linkRepository;
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _userManager = userManager;
        }

        [HttpGet]
        public IActionResult GetStatus()
        {
            var userIdStr = _userManager.GetUserId(User);
            if (!long.TryParse(userIdStr, out var userId))
            {
                return Unauthorized();
            }

            var linked = _linkRepository.Query().Any(x => x.UserId == userId);
            return Ok(new { linked });
        }

        [HttpDelete]
        public async Task<IActionResult> Unlink()
        {
            var userIdStr = _userManager.GetUserId(User);
            if (!long.TryParse(userIdStr, out var userId))
            {
                return Unauthorized();
            }

            var link = _linkRepository.Query().FirstOrDefault(x => x.UserId == userId);
            if (link == null)
            {
                return NotFound();
            }

            _linkRepository.Remove(link);
            await _linkRepository.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost]
        public async Task<IActionResult> Generate()
        {
            var userIdStr = _userManager.GetUserId(User);
            if (!long.TryParse(userIdStr, out var userId))
            {
                return Unauthorized();
            }

            var token = GetCachedToken();
            if (token == null)
            {
                return StatusCode(503, new { error = "Telegram бот не налаштований." });
            }

            var botUsername = await GetCachedBotUsernameAsync(token);
            if (botUsername == null)
            {
                return StatusCode(503, new { error = "Не вдалося отримати інформацію про бота." });
            }

            var userKey = $"TelegramLinkUser:{userId}";
            if (_cache.TryGetValue(userKey, out string oldCode))
            {
                _cache.Remove($"TelegramLinkCode:{oldCode}");
            }

            string code;
            do
            {
                code = GenerateSecureCode();
            } while (_cache.TryGetValue($"TelegramLinkCode:{code}", out _));

            _cache.Set($"TelegramLinkCode:{code}", userId, CodeExpiry);
            _cache.Set(userKey, code, CodeExpiry);

            return Ok(new { deepLink = $"https://t.me/{botUsername}?start={code}" });
        }

        private string GetCachedToken()
        {
            if (_cache.TryGetValue(TokenCacheKey, out string token))
            {
                return token;
            }

            token = _appSettingRepository.Query()
                .Where(x => x.Id == TokenCacheKey)
                .Select(x => x.Value)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            _cache.Set(TokenCacheKey, token, TokenCacheExpiry);
            return token;
        }

        private async Task<string> GetCachedBotUsernameAsync(string token)
        {
            if (_cache.TryGetValue(UsernameCacheKey, out string username))
            {
                return username;
            }

            var httpClient = _httpClientFactory.CreateClient("TelegramBot");
            var bot = new TelegramBotClient(token, httpClient);
            var me = await bot.GetMe();
            username = me.Username;

            _cache.Set(UsernameCacheKey, username, UsernameCacheExpiry);
            return username;
        }

        private static string GenerateSecureCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

            int maxAcceptable = 256 - (256 % chars.Length);
            var code = new char[8];
            var i = 0;
            while (i < code.Length)
            {
                var b = RandomNumberGenerator.GetBytes(1)[0];
                if (b < maxAcceptable)
                {
                    code[i++] = chars[b % chars.Length];
                }
            }
            return new string(code);
        }
    }
}
