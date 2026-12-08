using FinNex.Application.DTOs.HR.Isci;
using FinNex.Application.DTOs.Sikayet;
using FinNex.Application.Interfaces.Communication;
using FinNex.Application.Interfaces.Pid;
using FinNex.Domain.Entities.Communication;
using FinNex.Domain.Entities.HR;
using FinNex.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinNex.Application.Services.Pid;

public class SikayetService : ISikayetService
{
    private readonly IUnitOfWork _uow;
    private readonly IIsciService _isciService;
    private readonly IBildirisService _bildirisService;

    public SikayetService(IUnitOfWork uow, IIsciService isciService, IBildirisService bildirisService)
    {
        _uow = uow;
        _isciService = isciService;
        _bildirisService = bildirisService;
    }

    public async Task<IList<SikayetListDto>> HamisiniGetirAsync(SikayetFiltrDto? filtr = null)
    {
        var sorgu = _uow.Repository<Sikayet>().Query()
            .Include(x => x.Departament)
            .Include(x => x.TeyinEdenIsci)
            .AsQueryable();

        if (filtr != null)
        {
            if (filtr.DepartamentId.HasValue)
                sorgu = sorgu.Where(x => x.DepartamentId == filtr.DepartamentId.Value);

            if (filtr.Status.HasValue)
                sorgu = sorgu.Where(x => x.Status == filtr.Status.Value);

            if (filtr.BasTarix.HasValue)
                sorgu = sorgu.Where(x => x.DaxilOlmaTarixi.Date >= filtr.BasTarix.Value.Date);

            if (filtr.SonTarix.HasValue)
                sorgu = sorgu.Where(x => x.DaxilOlmaTarixi.Date <= filtr.SonTarix.Value.Date);

            if (!string.IsNullOrWhiteSpace(filtr.Axtaris))
            {
                var axtaris = filtr.Axtaris.Trim();
                sorgu = sorgu.Where(x => x.MusteriAdSoyad.Contains(axtaris) || x.Metn.Contains(axtaris));
            }
        }

        return await sorgu
            .OrderByDescending(x => x.DaxilOlmaTarixi)
            .Select(x => new SikayetListDto
            {
                Id = x.Id,
                MusteriAdSoyad = x.MusteriAdSoyad,
                Kanali = x.Kanali,
                DaxilOlmaTarixi = x.DaxilOlmaTarixi,
                Status = x.Status,
                DepartamentAdi = x.Departament != null ? x.Departament.Ad : null,
                TeyinEdenAdi = x.TeyinEdenIsci != null ? (x.TeyinEdenIsci.Ad + " " + x.TeyinEdenIsci.Soyad) : null
            })
            .ToListAsync();
    }

    public async Task<SikayetDetailDto?> IdIleGetirAsync(int id)
    {
        var x = await _uow.Repository<Sikayet>().Query()
            .Include(s => s.Departament)
            .Include(s => s.TeyinEdenIsci)
            .Include(s => s.NeticeYazanIsci)
            .Include(s => s.Sendeler).ThenInclude(se => se.YukleyenIsci)
            .Include(s => s.Hedefler).ThenInclude(h => h.Isci)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (x == null) return null;

        return new SikayetDetailDto
        {
            Id = x.Id,
            MusteriAdSoyad = x.MusteriAdSoyad,
            MusteriTelefon = x.MusteriTelefon,
            MusteriEmail = x.MusteriEmail,
            MusteriUnvan = x.MusteriUnvan,
            Metn = x.Metn,
            Kanali = x.Kanali,
            DaxilOlmaTarixi = x.DaxilOlmaTarixi,
            TapshiriqId = x.TapshiriqId,
            Status = x.Status,
            DepartamentId = x.DepartamentId,
            DepartamentAdi = x.Departament?.Ad,
            TeyinEdenAdi = x.TeyinEdenIsci != null ? (x.TeyinEdenIsci.Ad + " " + x.TeyinEdenIsci.Soyad) : null,
            TeyinTarixi = x.TeyinTarixi,
            TeyinQeyd = x.TeyinQeyd,
            // Silinmiş hədəf sətirləri (yenidən ünvanlamada köhnələr yumşaq silinir) filtrdə —
            // Include() özü !Silinib filtrləmir, əl ilə atılır (Sendeler-dəki eyni qayda).
            HedefIsciIdleri = x.Hedefler.Where(h => !h.Silinib).Select(h => h.IsciId).ToList(),
            HedefAdlari = x.Hedefler.Where(h => !h.Silinib && h.Isci != null)
                .Select(h => h.Isci!.Ad + " " + h.Isci!.Soyad).ToList(),
            NeticeYazanAdi = x.NeticeYazanIsci != null ? (x.NeticeYazanIsci.Ad + " " + x.NeticeYazanIsci.Soyad) : null,
            NeticeTarixi = x.NeticeTarixi,
            Netice = x.Netice,
            // Silinmiş sənədlər filtrdə — Include() özü !Silinib filtrləmir, əl ilə atılır
            Sendeler = x.Sendeler
                .Where(se => !se.Silinib)
                .OrderByDescending(se => se.YaradilmaTarixi)
                .Select(se => new SikayetSenedDto
                {
                    Id = se.Id,
                    FaylAdi = se.FaylAdi,
                    FaylYolu = se.FaylYolu,
                    YukleyenAdi = se.YukleyenIsci.Ad + " " + se.YukleyenIsci.Soyad,
                    YaradilmaTarixi = se.YaradilmaTarixi
                })
                .ToList()
        };
    }

    public async Task<bool> NeticeYazAsync(SikayetNeticeDto dto, int isciId)
    {
        if (dto.Status is not (SikayetStatus.Neticelendi or SikayetStatus.Redd))
            return false;

        var entity = await _uow.Repository<Sikayet>().Query()
            .FirstOrDefaultAsync(x => x.Id == dto.SikayetId);

        if (entity == null) return false;
        if (entity.Status is SikayetStatus.Neticelendi or SikayetStatus.Redd)
            return false; // artıq bağlanıb

        // Şöbə işçisi YALNIZ öz departamentinə ünvanlanmış şikayəti nəticələndirə bilər
        var isciDep = await AktivDepartamentIdAsync(isciId);
        if (isciDep == null || entity.DepartamentId != isciDep)
            return false;

        // isciId=0 → AppUser-in Isci-yə bağlı deyil (Admin/sistem hesabı); FK-ni pozmasın deyə null yazılır.
        entity.NeticeYazanIsciId = isciId > 0 ? isciId : null;
        entity.NeticeTarixi = DateTime.Now;
        entity.Netice = dto.Netice;
        entity.Status = dto.Status;

        await _uow.YaddaSaxlaAsync();
        return true;
    }

    public async Task<IList<SikayetSenedDto>> SenedleriGetirAsync(int sikayetId)
    {
        return await _uow.Repository<SikayetSened>().Query()
            .Include(x => x.YukleyenIsci)
            .Where(x => x.SikayetId == sikayetId)
            .OrderByDescending(x => x.YaradilmaTarixi)
            .Select(x => new SikayetSenedDto
            {
                Id = x.Id,
                FaylAdi = x.FaylAdi,
                FaylYolu = x.FaylYolu,
                YukleyenAdi = x.YukleyenIsci.Ad + " " + x.YukleyenIsci.Soyad,
                YaradilmaTarixi = x.YaradilmaTarixi
            })
            .ToListAsync();
    }

    public async Task<bool> SenedSilAsync(int senedId, int isciId)
    {
        var entity = await _uow.Repository<SikayetSened>().Query()
            .FirstOrDefaultAsync(x => x.Id == senedId);

        if (entity == null) return false;

        await _uow.Repository<SikayetSened>().YumshakSilAsync(entity.Id);
        await _uow.YaddaSaxlaAsync();
        return true;
    }

    public async Task<int> SenedYukleAsync(int sikayetId, SikayetSenedDto dto, int isciId)
    {
        var entity = new SikayetSened
        {
            SikayetId = sikayetId,
            FaylAdi = dto.FaylAdi,
            FaylYolu = dto.FaylYolu,
            YukleyenIsciId = isciId
        };

        await _uow.Repository<SikayetSened>().YaratAsync(entity);
        await _uow.YaddaSaxlaAsync();

        return entity.Id;
    }

    public async Task<bool> SilAsync(int id, int isciId)
    {
        var entity = await _uow.Repository<Sikayet>().Query()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (entity == null) return false;

        await _uow.Repository<Sikayet>().YumshakSilAsync(entity.Id);
        await _uow.YaddaSaxlaAsync();
        return true;
    }

    public async Task<bool> UnvanlaAsync(SikayetUnvanlaDto dto, int isciId)
    {
        var entity = await _uow.Repository<Sikayet>().Query()
            .FirstOrDefaultAsync(x => x.Id == dto.SikayetId);

        if (entity == null) return false;
        if (entity.Status is SikayetStatus.Neticelendi or SikayetStatus.Redd)
            return false; // bağlanmış şikayət yenidən ünvanlana bilməz

        DepartamentTeyinEt(entity, dto.DepartamentId, dto.TeyinQeyd, isciId);
        await _uow.YaddaSaxlaAsync();

        await HedefleriVeBildirisleriTetbiqEtAsync(entity, dto.DepartamentId, dto.HedefIsciIdleri);
        return true;
    }

    public async Task<int> YaratAsync(SikayetYaratDto dto, int isciId)
    {
        var entity = new Sikayet
        {
            MusteriAdSoyad = dto.MusteriAdSoyad,
            MusteriTelefon = dto.MusteriTelefon,
            MusteriEmail = dto.MusteriEmail,
            MusteriUnvan = dto.MusteriUnvan,
            Metn = dto.Metn,
            Kanali = dto.Kanali,
            DaxilOlmaTarixi = dto.DaxilOlmaTarixi,
            TapshiriqId = dto.TapshiriqId,
            Status = SikayetStatus.Yeni
        };

        // Yaradılma anında Departament seçilibsə, ayrıca "Ünvanla" addımına ehtiyac
        // qalmadan bir addımda ünvanlanır — UnvanlaAsync-in EYNİ qaydasından (DepartamentTeyinEt).
        if (dto.DepartamentId.HasValue)
            DepartamentTeyinEt(entity, dto.DepartamentId.Value, dto.TeyinQeyd, isciId);

        await _uow.Repository<Sikayet>().YaratAsync(entity);
        await _uow.YaddaSaxlaAsync();

        if (dto.DepartamentId.HasValue)
            await HedefleriVeBildirisleriTetbiqEtAsync(entity, dto.DepartamentId.Value, dto.HedefIsciIdleri);

        return entity.Id;
    }

    // Ünvanlama anında (həm Ünvanla, həm yaradılma-ilə-ünvanlama) çağırılır (08.12.2026).
    // 1) köhnə hədəf sətirlərini yumşaq silir (yenidən ünvanlamada köhnə seçim qalmasın),
    // 2) client-dən gələn HedefIsciIdleri-ni HƏMİN departamentin real işçiləri ilə KƏSİŞDİRİR
    //    (seçilmiş adamın başqa şöbəyə uydurma/köhnəlmiş ID göndərməsinin qarşısı alınır),
    // 3) nəticəni SikayetHedef-ə yazır,
    // 4) bildirişi — hədəf seçilibsə ONLARA, seçilməyibsə BÜTÜN şöbəyə (GetIscilerBySobeIdAsync) —
    //    ARDICIL göndərir (Task.WhenAll YOX — BildirisService paylaşılan DbContext işlədir).
    private async Task HedefleriVeBildirisleriTetbiqEtAsync(Sikayet entity, int departamentId, List<int>? hedefIsciIdleri)
    {
        var sobeIscileri = await _isciService.GetIscilerBySobeIdAsync(departamentId);

        var kohneHedefler = await _uow.Repository<SikayetHedef>().Query()
            .Where(h => h.SikayetId == entity.Id)
            .ToListAsync();
        foreach (var kh in kohneHedefler)
            await _uow.Repository<SikayetHedef>().YumshakSilAsync(kh.Id);

        var secilenler = (hedefIsciIdleri ?? new List<int>())
            .Intersect(sobeIscileri.Select(i => i.Id))
            .Distinct()
            .ToList();

        foreach (var isciId in secilenler)
        {
            await _uow.Repository<SikayetHedef>().YaratAsync(new SikayetHedef
            {
                SikayetId = entity.Id,
                IsciId = isciId
            });
        }

        if (secilenler.Count > 0 || kohneHedefler.Count > 0)
            await _uow.YaddaSaxlaAsync();

        var alanlar = secilenler.Count > 0
            ? sobeIscileri.Where(i => secilenler.Contains(i.Id)).ToList()
            : sobeIscileri.ToList();

        var bashliq = "Yeni şikayət ünvanlandı";
        var metn = $"\"{entity.MusteriAdSoyad}\" müştərisinin şikayəti şöbənizə ünvanlandı.";
        var redirectUrl = $"/User/SikayetNetice/Detail/{entity.Id}";

        foreach (var isci in alanlar)
        {
            await _bildirisService.YaratAsync(isci.Id, BildirisNovu.SikayetUnvanlandi, bashliq, metn, redirectUrl);
        }
    }

    // Departament təyinatının YEGANƏ yazıcısı — Ünvanla (mövcud şikayətə) VƏ Yarat
    // (yaradılma anında, departament seçilibsə) HƏR İKİSİ bura müraciət edir ki, status/FK
    // qaydası (isciId=0 → null) iki yerdə AYRI-AYRI YAZILIB BİRİ UNUDULMASIN.
    private static void DepartamentTeyinEt(Sikayet entity, int departamentId, string? teyinQeyd, int isciId)
    {
        // isciId=0 → AppUser-in Isci-yə bağlı deyil (Admin/sistem hesabı); FK-ni pozmasın deyə null yazılır
        // (real hadisə, 08.12.2026: Admin hesabı ilə Ünvanla edəndə FK_Sikayetler_Isciler_TeyinEdenIsciId pozulurdu).
        entity.DepartamentId = departamentId;
        entity.TeyinEdenIsciId = isciId > 0 ? isciId : null;
        entity.TeyinTarixi = DateTime.Now;
        entity.TeyinQeyd = teyinQeyd;

        if (entity.Status == SikayetStatus.Yeni)
            entity.Status = SikayetStatus.Unvanlandi;
    }

    public async Task<bool> YenileAsync(SikayetEditDto dto, int isciId)
    {
        var entity = await _uow.Repository<Sikayet>().Query()
            .FirstOrDefaultAsync(x => x.Id == dto.Id);

        if (entity == null) return false;
        if (entity.Status != SikayetStatus.Yeni)
            return false; // yalnız hələ ünvanlanmamış şikayət redaktə edilə bilər

        entity.MusteriAdSoyad = dto.MusteriAdSoyad;
        entity.MusteriTelefon = dto.MusteriTelefon;
        entity.MusteriEmail = dto.MusteriEmail;
        entity.MusteriUnvan = dto.MusteriUnvan;
        entity.Metn = dto.Metn;
        entity.Kanali = dto.Kanali;
        entity.DaxilOlmaTarixi = dto.DaxilOlmaTarixi;

        await _uow.YaddaSaxlaAsync();
        return true;
    }

    public async Task<int> YeniSayAsync()
    {
        return await _uow.Repository<Sikayet>().Query()
            .CountAsync(s => s.Status == SikayetStatus.Yeni);
    }

    public async Task<IList<SikayetListDto>> MeninSobemAsync(int isciId)
    {
        var departamentId = await AktivDepartamentIdAsync(isciId);
        if (departamentId == null) return new List<SikayetListDto>();

        return await HamisiniGetirAsync(new SikayetFiltrDto { DepartamentId = departamentId });
    }

    private async Task<int?> AktivDepartamentIdAsync(int isciId)
    {
        var teyinat = await _uow.Repository<IsciTeyinat>().Query()
            .FirstOrDefaultAsync(t => t.IsciId == isciId && t.Aktivdir);

        return teyinat?.DepartamentId;
    }
}