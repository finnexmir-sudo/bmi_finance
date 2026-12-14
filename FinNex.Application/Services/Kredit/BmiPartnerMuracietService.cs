using FinNex.Application.Interfaces.Kredit;
using FinNex.Domain.Entities.Kredit;
using FinNex.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinNex.Application.Services.Kredit
{
    public class BmiPartnerMuracietService : IBmiPartnerMuracietService
    {
        private readonly IUnitOfWork _uow;

        public BmiPartnerMuracietService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<bool> IstinadVarsaAsync(Guid istinad)
        {
            return await _uow.Repository<BmiPartnerMuraciet>().Query()
                .AnyAsync(x => x.Istinad == istinad);
        }

        public async Task<(BmiPartnerMuraciet Qeyd, bool YeniYaradildi)> QeydEtAsync(BmiPartnerMuraciet entity)
        {
            // Idempotentlik — sinxron xidməti şəbəkə xətasından sonra EYNİ sətri
            // TƏKRAR göndərə bilər. Açar `Istinad`-dır, partnyorun "id"-si DEYİL
            // (bax entity-nin öz şərhi — "id" partnyorun öz tərəfində sadəcə
            // səhifələmə kursorudur, baza bərpa olunsa təkrarlana bilər).
            var movcud = await _uow.Repository<BmiPartnerMuraciet>().Query()
                .FirstOrDefaultAsync(x => x.Istinad == entity.Istinad);
            if (movcud != null)
                return (movcud, false);

            entity.Status = BmiPartnerMuracietStatus.Yeni;
            if (entity.MuracietTarixi == default)
                entity.MuracietTarixi = DateTime.Now;
            entity.YaradilmaTarixi = DateTime.Now;

            await _uow.Repository<BmiPartnerMuraciet>().YaratAsync(entity);
            await _uow.YaddaSaxlaAsync();
            return (entity, true);
        }

        public async Task PartnerTesdiqIsaretleAsync(IEnumerable<Guid> istinadlar)
        {
            var dest = istinadlar.Distinct().ToList();
            if (dest.Count == 0) return;

            // ⚠️ Status/BaxanIsciId-dən TAM MÜSTƏQİL — bax entity-nin öz şərhi:
            // sətir hələ "Yeni" olsa belə, partnyora təsdiq göndərilməlidir.
            var setirler = await _uow.Repository<BmiPartnerMuraciet>().Query()
                .Where(x => dest.Contains(x.Istinad))
                .ToListAsync();

            if (setirler.Count == 0) return;

            var indi = DateTime.Now;
            foreach (var s in setirler)
            {
                s.PartnerTesdiqTarixi = indi;
                await _uow.Repository<BmiPartnerMuraciet>().YenileAsync(s);
            }
            await _uow.YaddaSaxlaAsync();
        }

        public async Task<IList<BmiPartnerMuraciet>> YeniSiyahiAsync()
        {
            return await _uow.Repository<BmiPartnerMuraciet>().Query()
                .Where(x => !x.Silinib && x.Status == BmiPartnerMuracietStatus.Yeni)
                .OrderBy(x => x.MuracietTarixi)
                .ToListAsync();
        }

        public async Task<IList<BmiPartnerMuraciet>> SiyahiAsync(BmiPartnerMuracietStatus? status = null)
        {
            var q = _uow.Repository<BmiPartnerMuraciet>().Query().Where(x => !x.Silinib);
            if (status.HasValue) q = q.Where(x => x.Status == status.Value);

            return await q.Include(x => x.BaxanIsci)
                          .Include(x => x.KreditMuraciet)
                          .OrderByDescending(x => x.MuracietTarixi)
                          .ToListAsync();
        }

        public async Task<BmiPartnerMuraciet?> IdIleGetirAsync(int id)
        {
            return await _uow.Repository<BmiPartnerMuraciet>().Query()
                .Include(x => x.BaxanIsci)
                .Include(x => x.KreditMuraciet)
                .FirstOrDefaultAsync(x => !x.Silinib && x.Id == id);
        }

        public async Task<KreditMuraciet> QebulEtAsync(int intakeId, int baxanIsciId, string? qeyd)
        {
            var intake = await _uow.Repository<BmiPartnerMuraciet>().Query()
                            .FirstOrDefaultAsync(x => x.Id == intakeId && !x.Silinib)
                ?? throw new InvalidOperationException("Müraciət tapılmadı.");

            if (intake.Status != BmiPartnerMuracietStatus.Yeni)
                throw new InvalidOperationException(
                    "Yalnız 'Yeni' statusundakı giriş qəbul edilə bilər — bu sətir artıq qərarlaşdırılıb.");

            // Atomiklik üçün QƏSDƏN IKreditMuracietService.YaratAsync ÇAĞIRILMIR —
            // o, ÖZ SaveChanges-ini apardığı üçün intake-in Qebul statusu ilə eyni
            // tranzaksiyada yazılmazdı (iki ayrı SaveChanges = yarımçıq uğursuzluq riski).
            // Burada təkrarlanan sahələr KreditMuracietService.YaratAsync-ın elə
            // özünün etdiyi trivial defolt-sahə təyinləridir (status/tarix/icraçı) —
            // CLAUDE.md-nin kopyala-yapışdır qadağası hesablama/düstura aiddir, bu deyil.
            var kredit = new KreditMuraciet
            {
                AdSoyadAtaAdi = intake.AdSoyadAtaAdi,
                FIN = intake.FIN,
                KreditMeblegi = intake.KreditMeblegi,
                Valyuta = intake.Valyuta,
                KreditMuddeti = intake.KreditMuddeti,
                IsYeri = intake.IsYeri,
                EmekHaqqi = intake.EmekHaqqi,
                Telefon = intake.Telefon,
                Meqsed = intake.Meqsed,
                MuracietTarixi = intake.MuracietTarixi,
                Menbe = KreditMuracietMenbe.BmiPartner,
                Status = KreditMuracietStatus.Yeni,
                Qeyd = qeyd,
                YaradanIcraciId = baxanIsciId,
                YaradilmaTarixi = DateTime.Now
            };
            await _uow.Repository<KreditMuraciet>().YaratAsync(kredit);

            intake.Status = BmiPartnerMuracietStatus.Qebul;
            intake.BaxanIsciId = baxanIsciId;
            intake.BaxilmaTarixi = DateTime.Now;
            intake.YenileyenIcraciId = baxanIsciId;
            intake.YenilenmeTarixi = DateTime.Now;
            intake.KreditMuraciet = kredit;
            await _uow.Repository<BmiPartnerMuraciet>().YenileAsync(intake);

            // TƏK SaveChanges — hər ikisi (yeni KreditMuraciet + intake-in statusu/FK-sı)
            // eyni tranzaksiyada, ya BİRLİKDƏ yazılır, ya HEÇ BİRİ.
            await _uow.YaddaSaxlaAsync();

            return kredit;
        }

        public async Task ReddEtAsync(int intakeId, int baxanIsciId, string? sebeb)
        {
            var intake = await _uow.Repository<BmiPartnerMuraciet>().Query()
                            .FirstOrDefaultAsync(x => x.Id == intakeId && !x.Silinib)
                ?? throw new InvalidOperationException("Müraciət tapılmadı.");

            if (intake.Status != BmiPartnerMuracietStatus.Yeni)
                throw new InvalidOperationException(
                    "Yalnız 'Yeni' statusundakı giriş rədd edilə bilər — bu sətir artıq qərarlaşdırılıb.");

            intake.Status = BmiPartnerMuracietStatus.Redd;
            intake.ReddSebebi = string.IsNullOrWhiteSpace(sebeb) ? null : sebeb.Trim();
            intake.BaxanIsciId = baxanIsciId;
            intake.BaxilmaTarixi = DateTime.Now;
            intake.YenileyenIcraciId = baxanIsciId;
            intake.YenilenmeTarixi = DateTime.Now;

            await _uow.Repository<BmiPartnerMuraciet>().YenileAsync(intake);
            await _uow.YaddaSaxlaAsync();
        }
    }
}
