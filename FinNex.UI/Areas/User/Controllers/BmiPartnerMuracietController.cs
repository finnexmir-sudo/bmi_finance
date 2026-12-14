using FinNex.Application.Interfaces.Kredit;
using FinNex.Domain;
using FinNex.Domain.Entities.Kredit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FinNex.UI.Areas.User.Controllers
{
    /// <summary>
    /// bmibaku.az-dan (partnyor saytı) gələn, HƏLƏ YOXLANILMAMIŞ kredit müraciətlərinin
    /// (BmiPartnerMuraciet — giriş/intake cədvəli) işçi baxış ekranı.
    ///
    /// ⚠️ Bu, KreditMuracietController-dən AYRIDIR — qəsdən. Partnyor saytından gələn
    /// anonim, hələ yoxlanılmamış məlumat birbaşa komitə axınına (KreditMuraciet) qarışmır.
    /// İşçi burada "Qəbul et" edəndə YALNIZ O ZAMAN real KreditMuraciet sətri yaranır
    /// (bax IBmiPartnerMuracietService.QebulEtAsync) — bundan sonra həmin müraciət adi
    /// kredit-müraciəti axınına (/User/KreditMuraciet/Detail) düşür.
    /// </summary>
    [Area("User")]
    [Authorize]
    public class BmiPartnerMuracietController : Controller
    {
        private readonly IBmiPartnerMuracietService _bmiPartnerService;
        private readonly IKreditBaxanIsciService _baxanIsciService;
        private readonly UserManager<AppUser> _userManager;

        public BmiPartnerMuracietController(
            IBmiPartnerMuracietService bmiPartnerService,
            IKreditBaxanIsciService baxanIsciService,
            UserManager<AppUser> userManager)
        {
            _bmiPartnerService = bmiPartnerService;
            _baxanIsciService = baxanIsciService;
            _userManager = userManager;
        }

        // KreditMuracietController.GetAccessAsync()-in EYNİ naxışı — "kredit baxan" icazəsi
        // onsuz da bu müraciətlərə baxmaq üçün MƏNALIDIR (eyni iş axınının ilkin mərhələsi).
        public sealed record BmiPartnerAccess(int? IsciId, bool IsAdmin, bool IsBaxan)
        {
            public bool CanSee => IsAdmin || IsBaxan;
        }

        private async Task<BmiPartnerAccess> GetAccessAsync()
        {
            var appUser = await _userManager.GetUserAsync(User);
            var isciId = appUser?.IsciId;
            var isAdmin = User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.KreditAdmin);

            var isBaxan = false;
            if (isciId.HasValue)
            {
                isBaxan = await _baxanIsciService.BaxaBilerMiAsync(isciId.Value);
            }
            return new BmiPartnerAccess(isciId, isAdmin, isBaxan);
        }

        private IActionResult Icazesiz() => Forbid();

        // GET: /User/BmiPartnerMuraciet/Index?status=0
        public async Task<IActionResult> Index(int? status)
        {
            var erisim = await GetAccessAsync();
            if (!erisim.CanSee) return Icazesiz();

            BmiPartnerMuracietStatus? secilmis = status.HasValue
                ? (BmiPartnerMuracietStatus)status.Value
                : null;

            var hamisi = await _bmiPartnerService.SiyahiAsync();
            var saylar = new Dictionary<int, int>
            {
                [0] = hamisi.Count(x => x.Status == BmiPartnerMuracietStatus.Yeni),
                [1] = hamisi.Count(x => x.Status == BmiPartnerMuracietStatus.Qebul),
                [2] = hamisi.Count(x => x.Status == BmiPartnerMuracietStatus.Redd),
            };

            var siyahi = secilmis.HasValue
                ? hamisi.Where(x => x.Status == secilmis.Value).ToList()
                : hamisi;

            ViewBag.SecilmisStatus = status;
            ViewBag.StatusSaylari = saylar;
            ViewBag.Erisim = erisim;
            return View(siyahi);
        }

        // GET: /User/BmiPartnerMuraciet/Detail/5
        public async Task<IActionResult> Detail(int id)
        {
            var erisim = await GetAccessAsync();
            if (!erisim.CanSee) return Icazesiz();

            var qeyd = await _bmiPartnerService.IdIleGetirAsync(id);
            if (qeyd == null)
            {
                TempData["Error"] = "Müraciət tapılmadı.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Erisim = erisim;
            return View(qeyd);
        }

        // POST: /User/BmiPartnerMuraciet/QebulEt
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QebulEt(int id, string? qeyd)
        {
            var erisim = await GetAccessAsync();
            if (!erisim.CanSee) return Icazesiz();
            if (erisim.IsciId is null)
            {
                TempData["Error"] = "İşçi məlumatı tapılmadı — hesabınız bir işçi profili ilə əlaqələndirilməyib.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            try
            {
                var yeniMuraciet = await _bmiPartnerService.QebulEtAsync(id, erisim.IsciId.Value, qeyd);
                TempData["Success"] = $"Müraciət qəbul edildi — Kredit Müraciəti #{yeniMuraciet.Id} yaradıldı.";
                return RedirectToAction("Detail", "KreditMuraciet", new { id = yeniMuraciet.Id });
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Detail), new { id });
            }
        }

        // POST: /User/BmiPartnerMuraciet/ReddEt
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReddEt(int id, string? sebeb)
        {
            var erisim = await GetAccessAsync();
            if (!erisim.CanSee) return Icazesiz();
            if (erisim.IsciId is null)
            {
                TempData["Error"] = "İşçi məlumatı tapılmadı — hesabınız bir işçi profili ilə əlaqələndirilməyib.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            try
            {
                await _bmiPartnerService.ReddEtAsync(id, erisim.IsciId.Value, sebeb);
                TempData["Success"] = "Müraciət rədd edildi.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Detail), new { id });
        }
    }
}
