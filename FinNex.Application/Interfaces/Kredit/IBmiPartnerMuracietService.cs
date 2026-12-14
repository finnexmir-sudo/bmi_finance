using FinNex.Domain.Entities.Kredit;

namespace FinNex.Application.Interfaces.Kredit
{
    /// <summary>
    /// Giriş (intake) cədvəlinin servisi — bmibaku.az-dan gələn, HƏLƏ YOXLANILMAMIŞ
    /// müraciətlərin TƏK yazıcısı. Bax BmiPartnerMuraciet.cs-in baş şərhi: bu sətirlər
    /// KreditMuraciet-ə HEÇ VAXT avtomatik düşmür — yalnız QebulEtAsync (işçinin "Qəbul et"
    /// düyməsi) real müraciət yaradır.
    /// </summary>
    public interface IBmiPartnerMuracietService
    {
        /// <summary>Sinxronizasiya xidməti üçün — bu istinad artıq qeydə alınıbmı?</summary>
        Task<bool> IstinadVarsaAsync(Guid istinad);

        /// <summary>
        /// Sinxronizasiya xidməti çağırır. Idempotentdir — eyni Istinad artıq varsa,
        /// YENİ sətir YARATMIR, mövcud sətri olduğu kimi qaytarır (true=yeni yaradıldı,
        /// false=artıq mövcud idi, heç nə dəyişmədi).
        /// </summary>
        Task<(BmiPartnerMuraciet Qeyd, bool YeniYaradildi)> QeydEtAsync(BmiPartnerMuraciet entity);

        /// <summary>
        /// Partner-ə "tesdiq" POST-u UĞURLA getdikdən SONRA çağırılır — PartnerTesdiqTarixi-ni
        /// yazır. İşçinin baxış/status qərarından TAM MÜSTƏQİLDİR (bax entity-nin öz şərhi).
        /// </summary>
        Task PartnerTesdiqIsaretleAsync(IEnumerable<Guid> istinadlar);

        /// <summary>İşçi ekranı üçün — hələ "Yeni" statusunda olan, baxış gözləyən sətirlər.</summary>
        Task<IList<BmiPartnerMuraciet>> YeniSiyahiAsync();

        Task<IList<BmiPartnerMuraciet>> SiyahiAsync(BmiPartnerMuracietStatus? status = null);

        Task<BmiPartnerMuraciet?> IdIleGetirAsync(int id);

        /// <summary>
        /// Atomik "Qəbul et" — real KreditMuraciet-i YARADIR (Menbe=BmiPartner), giriş
        /// sətrini Qebul statusuna keçirib FK ilə bağlayır, HƏR İKİSİNİ TƏK SaveChanges-də
        /// yazır (bax servisin öz şərhi — IKreditMuracietService.YaratAsync QƏSDƏN çağırılmır).
        /// </summary>
        Task<KreditMuraciet> QebulEtAsync(int intakeId, int baxanIsciId, string? qeyd);

        Task ReddEtAsync(int intakeId, int baxanIsciId, string? sebeb);
    }
}
