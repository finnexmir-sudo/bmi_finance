using FinNex.Domain.Entities.HR;

namespace FinNex.Domain.Entities.Kredit
{
    /// <summary>
    /// Partnyor saytından (bmibaku.az) HTTPS pull ilə gələn, HƏLƏ YOXLANMAMIŞ
    /// kredit müraciətlərinin giriş (intake) cədvəli.
    ///
    /// ⚠️ BU, `KreditMuraciet` DEYİL — qəsdən AYRI cədvəldir. Partnyorun anonim
    /// saytından gələn məlumat (uydurma ad, yanlış FİN, boş razılıq) komitə
    /// axınına (KreditMuraciet) birbaşa qarışmamalıdır — "Bir Kəmiyyətə
    /// İKİ/ÜÇ Yazıcı" bugunun eyni ailəsindən bir risk: hər gələcək
    /// `KreditMuraciet` istehlakçısının "bu sətir etibarlıdırmı?" sualını
    /// xatırlayıb filtrləməsinə güvənmək əvəzinə, etibarsız data STRUKTUR
    /// SƏVİYYƏSİNDƏ ayrı saxlanılır. Yalnız işçinin "Qəbul et" addımı
    /// (bax `IBmiPartnerMuracietService.QebulEtAsync`) real `KreditMuraciet`
    /// sətri yaradır.
    /// </summary>
    public class BmiPartnerMuraciet : BaseEntity
    {
        // ─── Partnyor identifikasiyası ───────────────────────
        // ⚠️ `Istinad` TƏKDİR, partnyorun göndərdiyi "id" DEYİL — "id" onların
        // öz tərəflərində YALNIZ səhifələmə kursorudur, baza bərpa olunsa
        // TƏKRARLANA BİLƏR. Unikal açar kimi YALNIZ `Istinad` işlənməlidir.
        public Guid Istinad { get; set; }

        /// <summary>Partnyorun öz "id"-si — YALNIZ debug/diaqnostika üçün, kursor/unikal açar DEYİL.</summary>
        public string? PartnerId { get; set; }

        // ─── Müştəri məlumatları (partnyordan olduğu kimi) ───
        public string AdSoyadAtaAdi { get; set; } = null!;
        public string? FIN { get; set; }
        public decimal KreditMeblegi { get; set; }
        public string Valyuta { get; set; } = "AZN";
        public string? KreditMuddeti { get; set; }
        public string? IsYeri { get; set; }
        public decimal? EmekHaqqi { get; set; }
        public string? Telefon { get; set; }
        public string? Meqsed { get; set; }

        /// <summary>Partnyorun göndərdiyi sərbəst mətn ("Kredit kartları") — kodu YOX, adın özü.</summary>
        public string? MehsulAdi { get; set; }

        /// <summary>Partnyorun öz daxili açarı (məs. "card", "gold", "auto") — onların tərəfində sabitdir.</summary>
        public string? MehsulAcari { get; set; }

        // MKR/AsanFinans sorğusunun hüquqi əsası (partnyorun saytında müştəri
        // tərəfindən işarələnib) — dəyişməz sübut kimi saxlanılır, bizim
        // tərəfdə YENİDƏN soruşulmur.
        public bool? RaziliqKreditReyestri { get; set; }
        public bool? RaziliqAsanFinans { get; set; }
        public bool? RaziliqMelumatlarinDogrulugu { get; set; }
        public DateTime? RaziliqTarixi { get; set; }
        public string? RaziliqMetnVersiyasi { get; set; }

        public DateTime MuracietTarixi { get; set; }

        /// <summary>
        /// Bu sətrin partnyora NƏ VAXT təsdiqləndiyi (POST .../tesdiq uğurlu olub).
        /// `null` qalarsa — yerli yazı olub, amma təsdiq GETMƏYİB (şəbəkə xətası və s.),
        /// növbəti dövrədə YENİDƏN göndərilməlidir (YENİDƏN YAZILMADAN — `Istinad`
        /// artıq mövcuddur, yalnız təsdiq təkrarlanır).
        /// ⚠️ İŞÇİNİN BAXIŞ/QƏBUL STATUSUNDAN TAM MÜSTƏQİLDİR — sətir hələ
        /// `Yeni` olsa belə, partnyora təsdiq göndərilməlidir (partnyor
        /// tərəfi bunu "oxundu" sayır, bizim daxili iş axınımızla əlaqəsi yoxdur).
        /// </summary>
        public DateTime? PartnerTesdiqTarixi { get; set; }

        // ─── İşçi baxışı (status) ─────────────────────────────
        public BmiPartnerMuracietStatus Status { get; set; } = BmiPartnerMuracietStatus.Yeni;

        public int? BaxanIsciId { get; set; }
        public Isci? BaxanIsci { get; set; }
        public DateTime? BaxilmaTarixi { get; set; }

        /// <summary>Rədd səbəbi (sərbəst mətn) — YALNIZ `Status == Redd` olanda mənalıdır.</summary>
        public string? ReddSebebi { get; set; }

        // ─── "Qəbul et" nəticəsi ──────────────────────────────
        /// <summary>Bu sətrdən yaradılan əsl `KreditMuraciet` — YALNIZ `Status == Qebul` olanda dolu.</summary>
        public int? KreditMuracietId { get; set; }
        public KreditMuraciet? KreditMuraciet { get; set; }
    }

    public enum BmiPartnerMuracietStatus
    {
        Yeni = 0,
        Qebul = 1,
        Redd = 2
    }
}
