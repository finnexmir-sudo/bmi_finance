using FinNex.Application.DTOs.Sikayet;
using FinNex.Application.Interfaces.Pid;
using FinNex.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FinNex.UI.Areas.Pid.Controllers
{
    [Area("User")]
    [Authorize]
    public class SikayetNeticeController : Controller
    {
        private readonly ISikayetService _service;
        private readonly UserManager<AppUser> _userManager;

        public SikayetNeticeController(ISikayetService service, UserManager<AppUser> userManager)
        {
            _service = service;
            _userManager = userManager;
        }

        private async Task<int> CurrentIsciIdAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                throw new Exception("İstifadəçi tapılmadı.");
            return user.Id;
        }
        public async Task<IActionResult> Index()
        {
            var isciId = await CurrentIsciIdAsync();
            var siyahi = await _service.MeninSobemAsync(isciId);
            return View(siyahi);
        }
        public async Task<IActionResult> Detail(int id)
        {
            var isciId = await CurrentIsciIdAsync();
            var mendekiler = await _service.MeninSobemAsync(isciId);
            if (!mendekiler.Any(x => x.Id == id)) return Forbid();

            var dto = await _service.IdIleGetirAsync(id);
            if (dto == null) return NotFound();
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NeticeYaz(SikayetNeticeDto dto)
        {
            var isciId = await CurrentIsciIdAsync();
            var ok = await _service.NeticeYazAsync(dto, isciId);

            TempData[ok ? "Success" : "Error"] = ok
                ? "Nəticə yazıldı, şikayət bağlandı."
                : "Nəticə yazıla bilmədi — bu şikayət sizin departamentinizə aid deyil, yaxud artıq bağlanıb.";

            return RedirectToAction(nameof(Detail), new { id = dto.SikayetId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SenedYukle(int sikayetId, IFormFile fayl)
        {
            var isciId = await CurrentIsciIdAsync();
            var mendekiler = await _service.MeninSobemAsync(isciId);
            if (!mendekiler.Any(x => x.Id == sikayetId)) return Forbid();

            if (fayl == null || fayl.Length == 0)
            {
                TempData["Error"] = "Fayl seçilməyib.";
                return RedirectToAction(nameof(Detail), new { id = sikayetId });
            }

            var dmsRoot = Path.Combine(@"C:\FinNex_DMS", "sikayetler");
            Directory.CreateDirectory(dmsRoot);

            var diskAdi = $"{Guid.NewGuid()}{Path.GetExtension(fayl.FileName)}";
            await using (var fs = new FileStream(Path.Combine(dmsRoot, diskAdi), FileMode.Create))
            {
                await fayl.CopyToAsync(fs);
            }

            await _service.SenedYukleAsync(sikayetId, new SikayetSenedDto
            {
                FaylAdi = fayl.FileName,
                FaylYolu = Path.Combine("sikayetler", diskAdi)
            }, isciId);

            TempData["Success"] = "Sənəd yükləndi.";
            return RedirectToAction(nameof(Detail), new { id = sikayetId });
        }

    }
}
