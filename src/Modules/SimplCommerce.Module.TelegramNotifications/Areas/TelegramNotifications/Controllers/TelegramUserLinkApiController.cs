using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimplCommerce.Infrastructure.Data;
using SimplCommerce.Module.Core.Models;
using SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.ViewModels;
using SimplCommerce.Module.TelegramNotifications.Models;

namespace SimplCommerce.Module.TelegramNotifications.Areas.TelegramNotifications.Controllers
{
    [Area("TelegramNotifications")]
    [Authorize(Roles = "admin")]
    [Route("api/telegram/user-links")]
    public class TelegramUserLinkApiController : Controller
    {
        private readonly IRepository<TelegramUserLink> _linkRepository;
        private readonly IRepositoryWithTypedId<User, long> _userRepository;

        public TelegramUserLinkApiController(
            IRepository<TelegramUserLink> linkRepository,
            IRepositoryWithTypedId<User, long> userRepository)
        {
            _linkRepository = linkRepository;
            _userRepository = userRepository;
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            var links = _linkRepository.Query()
                .Join(_userRepository.Query(),
                    link => link.UserId,
                    user => user.Id,
                    (link, user) => new
                    {
                        link.Id,
                        link.UserId,
                        link.TelegramChatId,
                        UserName = user.FullName,
                        UserEmail = user.Email
                    })
                .ToList();
            return Ok(links);
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] TelegramUserLinkForm model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var existing = _linkRepository.Query().FirstOrDefault(x => x.UserId == model.UserId);
            if (existing != null)
            {
                existing.TelegramChatId = model.TelegramChatId;
            }
            else
            {
                _linkRepository.Add(new TelegramUserLink
                {
                    UserId = model.UserId,
                    TelegramChatId = model.TelegramChatId
                });
            }

            await _linkRepository.SaveChangesAsync();
            return Ok();
        }

        [HttpDelete("{userId}")]
        public async Task<IActionResult> Delete(long userId)
        {
            var link = _linkRepository.Query().FirstOrDefault(x => x.UserId == userId);
            if (link == null)
            {
                return NotFound();
            }

            _linkRepository.Remove(link);
            await _linkRepository.SaveChangesAsync();
            return NoContent();
        }
    }
}
