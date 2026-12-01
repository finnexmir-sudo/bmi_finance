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
/// ⚠️ Rəsmi AMB şablonunun (OS_Old.xlsx/OS_Yeni.xlsm) "ÖS-6" vərəqinin 44+ sətirlərindəki
/// ÖS-6.2 blokunun DƏQIQ hüceyrə/sətir koordinatları HƏLƏ CANLI TƏSDİQLƏNMƏYİB (yalnız
/// ÖS-6.1-in Kod 1-22 sətirləri, bax <see cref="MuhasibatOs61Dto"/>, təsdiqlənib) — ona görə
/// bu hesabat HƏLƏLİK rəsmi şablona YAZILMIR, yalnız öz ekranında göstərilir/ixrac olunur.
/// Rəsmi şablonun bu blokunun sətir/sütun xəritəsi gələcəkdə təsdiqlənəndə,
/// <c>HesabatController.Os61SablonDoldur</c>-un ARTIQ mövcud "Yaz(col, deyer)" naxışı bu
/// hesabata da asanlıqla tətbiq oluna bilər.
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
