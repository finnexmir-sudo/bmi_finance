namespace FinNex.Application.DTOs.Muhasibat;

/// <summary>
/// ÖS-6.2 (AMB "Ödəniş Statistikası" Əlavə 6.2) — statistik vahidin müştəri hesablarından
/// köçürmələr və daxilolmalar haqqında statistik hesabat.
///
/// 01.12.2026 — mühasibin real "Hesabat" vərəqi (Oktyabr 2026) ilə canlı Oracle sorğuları
/// (<c>odb.arh_dd</c>) addım-addım tutuşdurularaq hər iki bölmənin populyasiya/klassifikasiya
/// qaydası TAM təsdiqlənib (bax <c>docs/sql/muhasibat/98_Os62_Diaqnostika.sql</c>, Sections
/// B-ZZ/AA-MM). Nəticənin şəkli ÖS-6.1-dən (hesab sayı/sahib sayı) FƏRQLİDİR — bu hesabat
/// ƏMƏLİYYAT (köçürmə/daxilolma) sayı + həcmidir, ona görə ayrıca, "yastı" bir sətir
/// siyahısı kimi modelləşdirilib (hər sətir: bölmə × şəxs statusu × kateqoriya, +istəyə
/// bağlı kanal alt-bölgüsü) — ÖS-6.1-in D..K sütun sxemi BURAYA UYĞUN GƏLMİR.
///
/// 08.12.2026 — Rəsmi AMB şablonunun (OS_Old.xlsx) "ÖS-6" vərəqinin ÖS-6.2 blokunun
/// (Kod 1-45, Excel sətri = Kod+48) dəqiq hüceyrə/sətir koordinatları istifadəçinin iki
/// canlı diaqnostika çıxarışı ilə (<c>HesabatController.Os61SablonDiaqnostika</c>) TAM
/// TƏSDİQLƏNDİ. <c>HesabatController.Os61SablonDoldur</c>-a bu blok ƏLAVƏ EDİLDİ (bax
/// orada "FAZA 1" şərhi) — AMMA YALNIZ "ÖS-6" (köhnə şablon) vərəqində, "ÖS-Bank-6" (yeni
/// şablon) üçün bu xəritə HƏLƏ təsdiqlənməyib.
///
/// FAZA 1 (bu tarixdə tamamlandı) — 27 "yarpaq" (leaf, formula OLMAYAN) xanadan 12-si,
/// YALNIZ D (Sayı-Cəmi) və F (Həcm-Cəmi) sütunları: Köçürmə Kod 12,13,15,17,18,20 +
/// Daxilolma Kod 35,37,39,41,43,45 — bu dto-nun ARTIQ sınanmış sinifləşdirməsindən birbaşa
/// çıxır, yeni Oracle sorğusu/risk YOXDUR.
///
/// FAZA 2 (HƏLƏ EDİLMƏYİB, yeni canlı Oracle təsdiqi tələb edir) — qalan 15 yarpaq xana
/// (Köçürmənin bütöv "Bankdaxili" bölməsi, hər iki bölmənin sahibkar alt-qrupu, kanalın
/// mobil/PC/digər detalı, "Birbaşa debetləşmə") VƏ BÜTÜN E/G ("ondan xarici valyutada")
/// sütunları — <c>Muhasibat_OracleSorgular_OS62.sql</c>-in heç bir sorğusu valyuta kodu/
/// xarici məbləğ seçmir, bu məlumat sistemdə hələ YOXDUR, "0" yazmaq "xarici valyutalı
/// əməliyyat yoxdur" demək olardı — bu, yoxlanmamış bir iddia olardı.
/// </summary>
public class MuhasibatOs62Dto
{
    public int Il { get; set; }
    public int Ay { get; set; }
    public bool Ugurlu { get; set; } = true;
    public string? Xeta { get; set; }
    public List<MuhasibatOs62SetirDto> Setirler { get; set; } = new();
}

public class MuhasibatOs62SetirDto
{
    /// <summary>"Köçürmələr" (göndərilən) və ya "Daxilolmalar" (qəbul edilən).</summary>
    public string Bolme { get; set; } = "";

    /// <summary>"Fiziki" və ya "Hüquqi" şəxs.</summary>
    public string SexsStatusu { get; set; } = "";

    /// <summary>Köçürmələrdə: "Ölkədaxili" / "Ölkəxarici". Daxilolmalarda: "Bankdaxili" /
    /// "Ölkədaxili" / "Ölkəxarici" (mühasibin "mənşə" bölgüsü).</summary>
    public string Kateqoriya { get; set; } = "";

    /// <summary>YALNIZ Köçürmələr bölməsinin kanal alt-sətirlərində dolu — "İnternet
    /// bankçılıq" / "Kağız daşıyıcı". Digər sətirlərdə (əsas 6-sətirlik bölgü, VƏ bütün
    /// Daxilolma sətirləri) boşdur — bu, həmin sətirlərin kanal üzrə AYRI-AYRI yox,
    /// BİRGƏ sayıldığını göstərir.</summary>
    public string? Kanal { get; set; }

    public int Sayi { get; set; }
    public decimal Hecm { get; set; }
}
