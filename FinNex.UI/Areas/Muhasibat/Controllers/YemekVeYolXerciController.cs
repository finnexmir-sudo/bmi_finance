using FinNex.Application.DTOs.HR.Maas;
using FinNex.Application.Interfaces.HR;
using FinNex.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinNex.UI.Areas.HR.Controllers
{
    [Area("Muhasibat")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Muhasib + "," + RoleNames.Rehber)]
    public class YemekVeYolXerciController : Controller
    {
        private readonly IYemekVeYolXerciService _yemekVeYolXerciService;
        public YemekVeYolXerciController(IYemekVeYolXerciService yemekVeYolXerciService)
        {
            _yemekVeYolXerciService = yemekVeYolXerciService;
        }

        public async Task<IActionResult> Index(int? il, int? ay)
        {
            var cIl = il ?? DateTime.Now.Year;
            var cAy = ay ?? DateTime.Now.Month;
            if (cAy < 1 || cAy > 12) cAy = DateTime.Now.Month;

            var setirler = await _yemekVeYolXerciService.GetSetirlerAsync(cIl, cAy);
            ViewBag.Il = cIl;
            ViewBag.Ay = cAy;
            ViewBag.Iller = Enumerable.Range(DateTime.Now.Year - 2, 4).ToList();
            ViewData["Title"] = "Aylıq Əlavə - Yemək xərci / Yol xərci";
            return View(setirler);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Saxla(int il, int ay, List<YemekVeYolXerciSetirDto> setirler)
        {
            var r = await _yemekVeYolXerciService.SaxlaAsync(il, ay, setirler ?? new List<YemekVeYolXerciSetirDto>());
            if (!r.Success)
            {
                TempData["Error"] = r.Message;
            }
            else
            {
                TempData["Success"] = r.Data > 0
                    ? $"Yadda saxlanıldı - {r.Data} qeyd yeniləndi." : "Dəyişiklik olmadı.";
            }

            return RedirectToAction(nameof(Index), new { il, ay });
        }
    }
}
