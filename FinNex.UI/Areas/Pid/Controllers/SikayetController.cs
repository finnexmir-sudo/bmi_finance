using ClosedXML.Excel;
using FinNex.Application.DTOs.Sikayet;
using FinNex.Application.Interfaces.Pid;
using FinNex.Application.Interfaces.Structur;
using FinNex.Application.Services.Pid;
using FinNex.Domain;
using FinNex.Domain.Entities.Communication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FinNex.UI.Areas.Pid.Controllers
{
    [Area("Pid")]
    [Authorize(Roles = "Admin,PID")]
    public class SikayetController : Controller
    {
        private readonly ISikayetService _sikayetService;
        private readonly IDepartmentService _departmentService;
        private readonly IIsciService _isciService;
        private readonly UserManager<AppUser> _userManager;

        public SikayetController(ISikayetService sikayetService, IDepartmentService departmentService, IIsciService isciService, UserManager<AppUser> userManager)
        {
            _sikayetService = sikayetService;
            _departmentService = departmentService;
            _isciService = isciService;
            _userManager = userManager;
        }

        // Departament seçiləndə (Yarat/Detail formunda) həmin şöbənin aktiv işçi
        // siyahısını AJAX-la gətirir — "kimlərə getsin" seçimi üçün (08.12.2026).
        // Rolsuz, [Authorize(Roles="Admin,PID")] sinif-səviyyəli atributu kifayətdir.
        [HttpGet]
        public async Task<IActionResult> GetIscilerBySobeId(int departamentId)
        {
            if (departamentId <= 0)
                return Json(Array.Empty<object>());

            var iscilerSiyahisi = await _isciService.GetIscilerBySobeIdAsync(departamentId);
            var netice = iscilerSiyahisi.Select(i => new { id = i.Id, ad = i.TamAd }).ToList();
            return Json(netice);
        }

        private async Task<int> CurrentIsciIdAsync()
        {
            var u = await _userManager.GetUserAsync(User);
            return u?.IsciId ?? 0;
        }

        public async Task<IActionResult> Index(SikayetFiltrDto sikayetFiltrDto)
        {
            var siyahi = await _sikayetService.HamisiniGetirAsync(sikayetFiltrDto);
            ViewBag.YeniSay = await _sikayetService.YeniSayAsync();
            ViewBag.Filter = sikayetFiltrDto;
            ViewBag.Departamentler = await _departmentService.HamisiniGetirAsync();
            return View(siyahi);
        }

        // Cari filtrlə UYĞUN gələn siyahını Excel-ə ixrac edir — "Filtrələ" düyməsinin
        // apardığı EYNİ GET sorğusunu (SikayetFiltrDto) qəbul edir, filtri TƏKRAR yazmır.
        public async Task<IActionResult> Excel(SikayetFiltrDto sikayetFiltrDto)
        {
            var siyahi = await _sikayetService.HamisiniGetirAsync(sikayetFiltrDto);

            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Şikayətlər");

            var headers = new[] { "№", "Müştəri", "Kanal", "Daxil olma tarixi", "Status", "Departament", "Ünvanlayan" };
            for (int i = 0; i < headers.Length; i++)
                ws.Cell(1, i + 1).Value = headers[i];

            var hRange = ws.Range(1, 1, 1, headers.Length);
            hRange.Style.Font.Bold = true;
            hRange.Style.Fill.BackgroundColor = XLColor.LightSteelBlue;

            for (int i = 0; i < siyahi.Count; i++)
            {
                var s = siyahi[i];
                int c = 1;
                ws.Cell(i + 2, c++).Value = s.Id;
                ws.Cell(i + 2, c++).Value = s.MusteriAdSoyad;
                ws.Cell(i + 2, c++).Value = SkKanaliMetn(s.Kanali);
                ws.Cell(i + 2, c++).Value = s.DaxilOlmaTarixi.ToString("dd.MM.yyyy HH:mm");
                ws.Cell(i + 2, c++).Value = SkStatusMetn(s.Status);
                ws.Cell(i + 2, c++).Value = s.DepartamentAdi ?? "—";
                ws.Cell(i + 2, c++).Value = s.TeyinEdenAdi ?? "—";

                if (s.Status == SikayetStatus.Redd)
                    ws.Row(i + 2).Style.Fill.BackgroundColor = XLColor.LightPink;
                else if (s.Status == SikayetStatus.Yeni)
                    ws.Row(i + 2).Style.Fill.BackgroundColor = XLColor.LightYellow;
            }

            ws.Columns().AdjustToContents();

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return File(ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Sikayetler_{DateTime.Today:yyyy-MM-dd}.xlsx");
        }

        // Index.cshtml-dəki @functions-un (SkKanaliMetn/SkStatusMetn) eyni görüntü
        // mətnini daşıyır — bu layihədə view-local helper-lər controller-dən çağırıla
        // bilmədiyi üçün (per-view helper konvensiyası, bax MuqavileBitmeController),
        // Excel ixracı üçün bura TƏKRARLANIB. Sırf etiket mətnidir, biznes qaydası deyil.
        private static string SkKanaliMetn(SikayetKanali k) => k switch
        {
            SikayetKanali.Mail => "Mail",
            SikayetKanali.Mektub => "Məktub",
            SikayetKanali.Telefon => "Telefon",
            SikayetKanali.Sexsen => "Şəxsən",
            _ => k.ToString()
        };

        private static string SkStatusMetn(SikayetStatus s) => s switch
        {
            SikayetStatus.Yeni => "Yeni",
            SikayetStatus.Unvanlandi => "Ünvanlandı",
            SikayetStatus.Baxilir => "Baxılır",
            SikayetStatus.Neticelendi => "Nəticələndi",
            SikayetStatus.Redd => "Rədd edildi",
            _ => s.ToString()
        };
        public async Task<IActionResult> Detail(int id)
        {
            var dto = await _sikayetService.IdIleGetirAsync(id);
            if (dto == null)
                return NotFound();

            ViewBag.Departamentler = await _departmentService.HamisiniGetirAsync();
            return View(dto);
        }
        public async Task<IActionResult> Yarat()
        {
            ViewBag.Departamentler = await _departmentService.HamisiniGetirAsync();
            return View(new SikayetYaratDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Yarat(SikayetYaratDto dto, IFormFile? fayl)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departamentler = await _departmentService.HamisiniGetirAsync();
                return View(dto);
            }

            var isciId = await CurrentIsciIdAsync();
            var id = await _sikayetService.YaratAsync(dto, isciId);

            // Departament yaradılma anında seçilibsə, YaratAsync onsuz da birbaşa ünvanlayıb —
            // mesaj buna görə dəyişir, əks halda köhnə (sonra Detail-dən ünvanlanacaq) axın qalır.
            var mesaj = dto.DepartamentId.HasValue
                ? "Şikayət qeydə alındı və ünvanlandı."
                : "Şikayət qeydə alındı.";

            if (fayl != null && fayl.Length > 0)
            {
                if (isciId == 0)
                {
                    // SikayetSened.YukleyenIsciId FK-si nullable DEYİL — Isci-yə bağlı olmayan
                    // (Admin/sistem) hesab sənəd yükləyə bilmir; şikayətin ÖZÜ isə artıq yaradılıb.
                    mesaj += " Sənəd yüklənmədi — hesabınız işçi (Isci) profili ilə əlaqələndirilməlidir.";
                }
                else
                {
                    await YukleVeSaxlaAsync(id, fayl, isciId);
                }
            }

            TempData["Success"] = mesaj;
            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unvanla(SikayetUnvanlaDto dto)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Departament seçilməyib.";
                return RedirectToAction(nameof(Detail), new { id = dto.SikayetId });
            }

            var isciId = await CurrentIsciIdAsync();
            var netice = await _sikayetService.UnvanlaAsync(dto, isciId);
            if (!netice)
            {
                TempData["Error"] = "Ünvanlama zamanı xəta baş verdi.";
                return RedirectToAction(nameof(Detail), new { id = dto.SikayetId });
            }

            // Uğurlu ünvanlamadan sonra PID artıq bu qeydin üstündə dayanmır — siyahıya qayıdır
            // (əvvəl Detail-ə redirect edirdi, eyni, hələ aktiv forma yenidən göstərilirdi).
            TempData["Success"] = "Şikayət ünvanlandı.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Redakte(int id)
        {
            var dto= await _sikayetService.IdIleGetirAsync(id);
            if (dto == null)
                return NotFound();
            if (dto.Status != SikayetStatus.Yeni)
            {
                TempData["Error"] = "Yalnız hələ ünvanlanmamış (Yeni) şikayət redaktə edilə bilər.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            return View(new SikayetEditDto
            {
                Id = dto.Id,
                MusteriAdSoyad = dto.MusteriAdSoyad,
                MusteriTelefon = dto.MusteriTelefon,
                MusteriEmail = dto.MusteriEmail,
                MusteriUnvan = dto.MusteriUnvan,
                Metn = dto.Metn,
                Kanali = dto.Kanali,
                DaxilOlmaTarixi = dto.DaxilOlmaTarixi
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Redakte(SikayetEditDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var isciId = await CurrentIsciIdAsync();
            var netice = await _sikayetService.YenileAsync(dto, isciId);
            if (!netice)
            {
                TempData["Error"] = "Yadda saxlanıla bilmədi — yalnız 'Yeni' statuslu şikayət redaktə edilə bilər.";
                return RedirectToAction(nameof(Detail), new { id = dto.Id });
            }

            TempData["Success"] = "Şikayət yeniləndi.";
            return RedirectToAction(nameof(Detail), new { id = dto.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        //sil metodunu yazaq
        public async Task<IActionResult> Sil(int id)
        {
            var isciId = await CurrentIsciIdAsync();
            var netice = await _sikayetService.SilAsync(id, isciId);
            if (!netice)
            {
                TempData["Error"] = "Şikayət silinə bilmədi.";
                return RedirectToAction(nameof(Detail), new { id });
            }
            TempData["Success"] = "Şikayət silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SenedYukle(int sikayetId, IFormFile fayl)
        {
            if (fayl == null || fayl.Length == 0)
            {
                TempData["Error"] = "Fayl seçilməyib.";
                return RedirectToAction(nameof(Detail), new { id = sikayetId });
            }

            var isciId = await CurrentIsciIdAsync();
            if (isciId == 0)
            {
                // SikayetSened.YukleyenIsciId FK-si nullable DEYİL — Isci-yə bağlı olmayan
                // (Admin/sistem) hesab yükləməsinə icazə vermirik, FK-ni pozardı.
                TempData["Error"] = "Sənəd yükləmək üçün hesabınız işçi (Isci) profili ilə əlaqələndirilməlidir.";
                return RedirectToAction(nameof(Detail), new { id = sikayetId });
            }

            await YukleVeSaxlaAsync(sikayetId, fayl, isciId);

            TempData["Success"] = "Sənəd yükləndi.";
            return RedirectToAction(nameof(Detail), new { id = sikayetId });
        }

        // Faylı diskə (C:\FinNex_DMS\sikayetler\) yazıb DB sətrini yaradan YEGANƏ yer —
        // SenedYukle (ayrıca yükləmə) VƏ Yarat POST (yaradılma anında əlavə, istəyə bağlı
        // sənəd) HƏR İKİSİ bura müraciət edir ki, "Fayl Yükləmə" qaydası (diskə yazma Controller-in
        // işidir) iki yerdə AYRI-AYRI YAZILIB BİRİ UNUDULMASIN.
        private async Task YukleVeSaxlaAsync(int sikayetId, IFormFile fayl, int isciId)
        {
            var dmsRoot = Path.Combine(@"C:\FinNex_DMS", "sikayetler");
            Directory.CreateDirectory(dmsRoot);

            var diskAdi = $"{Guid.NewGuid()}{Path.GetExtension(fayl.FileName)}";
            await using (var fs = new FileStream(Path.Combine(dmsRoot, diskAdi), FileMode.Create))
            {
                await fayl.CopyToAsync(fs);
            }

            await _sikayetService.SenedYukleAsync(sikayetId, new SikayetSenedDto
            {
                FaylAdi = fayl.FileName,
                FaylYolu = Path.Combine("sikayetler", diskAdi)
            }, isciId);
        }

        //Senedi sil metodu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SenedSil(int senedId, int sikayetId)
        {
            var isciId = await CurrentIsciIdAsync();
            var netice = await _sikayetService.SenedSilAsync(senedId, isciId);
            if (!netice)
            {
                TempData["Error"] = "Sənəd silinə bilmədi.";
                return RedirectToAction(nameof(Detail), new { id = sikayetId });
            }
            TempData["Success"] = "Sənəd silindi.";
            return RedirectToAction(nameof(Detail), new { id = sikayetId });
        }
    }
}
