using FinNex.Application.DTOs.Sikayet;
using FinNex.Application.Interfaces.Pid;
using FinNex.Domain.Entities.Communication;
using FinNex.Domain.Entities.HR;
using FinNex.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinNex.Application.Services.Pid;

public class SikayetService : ISikayetService
{
    private readonly IUnitOfWork _uow;

    public SikayetService(IUnitOfWork uow)
    {
        _uow = uow;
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

        return entity.Id;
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