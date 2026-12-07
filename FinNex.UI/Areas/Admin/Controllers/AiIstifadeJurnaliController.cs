using FinNex.Application.Interfaces.AI;
using FinNex.Domain;
using FinNex.Domain.Entities.AI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinNex.UI.Areas.Admin.Controllers;

/// <summary>
/// Admin → "AI İstifadə Jurnalı" — hər AI (Anthropic) çağırışının modul,
/// istifadəçi, token sayı və uğur/uğursuzluq tarixçəsi (07.12.2026).
/// </summary>
[Area("Admin")]
[Authorize(Roles = RoleNames.Admin)]
public class AiIstifadeJurnaliController : Controller
{
    private readonly IAiIstifadeJurnaliService _jurnal;

    public AiIstifadeJurnaliController(IAiIstifadeJurnaliService jurnal)
    {
        _jurnal = jurnal;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        AiModulAdi? modul   = null,
        string?     user    = null,
        string?     ugurlu  = null,
        string?     basTarix = null,
        string?     sonTarix = null,
        int         page    = 1)
    {
        bool? ugurluFiltr = ugurlu switch
        {
            "1" => true,
            "0" => false,
            _   => null
        };

        var bas = DateTime.TryParse(basTarix, out var b) ? (DateTime?)b : null;
        var son = DateTime.TryParse(sonTarix, out var s) ? (DateTime?)s : null;

        var netice = await _jurnal.SiyahiGetirAsync(
            modul: modul,
            istifadeci: user,
            ugurlu: ugurluFiltr,
            basTarix: bas,
            sonTarix: son,
            page: page,
            pageSize: 50);

        ViewBag.Netice      = netice;
        ViewBag.FilterModul  = modul;
        ViewBag.FilterUser   = user;
        ViewBag.FilterUgurlu = ugurlu;
        ViewBag.FilterBas    = basTarix;
        ViewBag.FilterSon    = sonTarix;

        return View();
    }
}
