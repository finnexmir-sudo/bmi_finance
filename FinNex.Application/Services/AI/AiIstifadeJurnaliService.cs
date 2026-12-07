using FinNex.Application.DTOs.AI;
using FinNex.Application.Interfaces.AI;
using FinNex.Domain;
using FinNex.Domain.Entities.AI;
using FinNex.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FinNex.Application.Services.AI;

public class AiIstifadeJurnaliService : IAiIstifadeJurnaliService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AppUser> _userManager;
    private readonly ILogger<AiIstifadeJurnaliService> _logger;

    private const int MaxMetnUzunluq = 1000;

    public AiIstifadeJurnaliService(IUnitOfWork unitOfWork, UserManager<AppUser> userManager, ILogger<AiIstifadeJurnaliService> logger)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task QeydEtAsync(
        AiModulAdi modul,
        string? aciqlama,
        string model,
        bool ugurlu,
        int? inputToken = null,
        int? outputToken = null,
        string? xetaMetni = null)
    {
        // Bu metod ÇAĞIRAN TƏRƏFƏ (əsl AI çağırışına) HEÇ VAXT istisna
        // ATMAMALIDIR — jurnal yazıla bilməsə belə, işçinin aldığı AI
        // cavabı buna görə pozulmamalıdır.
        try
        {
            // YaradanIcraciId ƏL İLƏ YAZILMIR — AppDbContext.SaveChangesAsync-in
            // audit interceptoru (EntityState.Added qolu) bunu HttpContext-dəki
            // cari istifadəçi ID-si ilə ŞƏRTSİZ üstələyir (bax CLAUDE.md).
            var entity = new AiIstifadeJurnali
            {
                Modul = modul,
                Aciqlama = Kes(aciqlama),
                Model = model ?? "",
                Ugurlu = ugurlu,
                InputToken = inputToken,
                OutputToken = outputToken,
                XetaMetni = Kes(xetaMetni)
            };

            await _unitOfWork.Repository<AiIstifadeJurnali>().YaratAsync(entity);
            await _unitOfWork.YaddaSaxlaAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI İstifadə Jurnalı qeydi yazıla bilmədi — modul={Modul}", modul);
        }
    }

    private static string? Kes(string? metn)
    {
        if (string.IsNullOrWhiteSpace(metn)) return null;
        var t = metn.Trim();
        return t.Length > MaxMetnUzunluq ? t[..(MaxMetnUzunluq - 1)] + "…" : t;
    }

    public async Task<AiIstifadeJurnaliSiyahiDto> SiyahiGetirAsync(
        AiModulAdi? modul = null,
        string? istifadeci = null,
        bool? ugurlu = null,
        DateTime? basTarix = null,
        DateTime? sonTarix = null,
        int page = 1,
        int pageSize = 50)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 50;

        // Bu cədvəl BaseEntity-dən törəsə də SİLİNMİR (yumşaq silmə YOXDUR) —
        // QueryAll() istifadə edirik ki, QueryAll/Query fərqi bu modulda
        // əhəmiyyətsizdir, amma gələcəkdə bir sətir yumşaq silinsə belə
        // audit tarixçəsindən itməsin.
        var sorgu = _unitOfWork.Repository<AiIstifadeJurnali>().QueryAll();

        if (modul.HasValue)
            sorgu = sorgu.Where(x => x.Modul == modul.Value);

        if (ugurlu.HasValue)
            sorgu = sorgu.Where(x => x.Ugurlu == ugurlu.Value);

        if (basTarix.HasValue)
            sorgu = sorgu.Where(x => x.YaradilmaTarixi >= basTarix.Value.Date);

        if (sonTarix.HasValue)
            sorgu = sorgu.Where(x => x.YaradilmaTarixi < sonTarix.Value.Date.AddDays(1));

        // İstifadəçi adına görə axtarış — nav property YOXDUR, ona görə
        // ƏVVƏLCƏ uyğun AppUser.Id-ləri TOPLU tapırıq, SONRA jurnalı onlara
        // görə süzürük (N+1 YOX — tək bir UserManager sorğusu).
        if (!string.IsNullOrWhiteSpace(istifadeci))
        {
            var axtarisli = istifadeci.Trim();
            var uyğunIdler = await _userManager.Users
                .Where(u => (u.UserName != null && u.UserName.Contains(axtarisli)) ||
                            (u.Ad != null && u.Ad.Contains(axtarisli)) ||
                            (u.Soyad != null && u.Soyad.Contains(axtarisli)))
                .Select(u => u.Id)
                .ToListAsync();

            sorgu = sorgu.Where(x => x.YaradanIcraciId != null && uyğunIdler.Contains(x.YaradanIcraciId.Value));
        }

        var total = await sorgu.CountAsync();

        var xam = await sorgu
            .OrderByDescending(x => x.YaradilmaTarixi)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync();

        var istifadeciIdleri = xam
            .Where(x => x.YaradanIcraciId.HasValue)
            .Select(x => x.YaradanIcraciId!.Value)
            .Distinct()
            .ToList();

        var adMap = new Dictionary<int, string>();
        if (istifadeciIdleri.Count > 0)
        {
            var users = await _userManager.Users
                .Where(u => istifadeciIdleri.Contains(u.Id))
                .ToListAsync();
            adMap = users.ToDictionary(u => u.Id, u => $"{u.Ad} {u.Soyad}".Trim());
        }

        var setirler = xam.Select(x => new AiIstifadeJurnaliSatirDto
        {
            Id = x.Id,
            Tarix = x.YaradilmaTarixi,
            Modul = x.Modul,
            Aciqlama = x.Aciqlama,
            Model = x.Model,
            InputToken = x.InputToken,
            OutputToken = x.OutputToken,
            Ugurlu = x.Ugurlu,
            XetaMetni = x.XetaMetni,
            IstifadeciAdi = x.YaradanIcraciId.HasValue && adMap.TryGetValue(x.YaradanIcraciId.Value, out var ad)
                ? ad
                : null
        }).ToList();

        return new AiIstifadeJurnaliSiyahiDto
        {
            Setirler = setirler,
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }
}
