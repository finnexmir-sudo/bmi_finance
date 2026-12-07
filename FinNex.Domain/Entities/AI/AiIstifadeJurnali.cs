namespace FinNex.Domain.Entities.AI;

/// <summary>
/// Hər bir real Anthropic (AI) API çağırışının qeydi — modul, qısa təsvir,
/// model, token sayı, uğur/uğursuzluq. Admin → "AI İstifadə Jurnalı"
/// siyahısının mənbəyidir (07.12.2026, istifadəçi tapşırığı).
///
/// BaseEntity-dən MİRAS ALIR (FealiyyetJurnali-dən fərqli olaraq, QƏSDƏN) —
/// "kim" sualının cavabı (YaradanIcraciId) AppDbContext-in SaveChangesAsync
/// interceptoru ilə AVTOMATİK, ƏLAVƏ KOD YAZMADAN gəlir (interceptor hər
/// yeni BaseEntity sətrinə bunu ŞƏRTSİZ yazır — bax CLAUDE.md "YaradanIcraciId
/// ƏL İLƏ YAZILMIR" qaydası). Göstərmə zamanı ad üçün ayrıca, TOPLU
/// UserManager&lt;AppUser&gt; axtarışı lazımdır (nav property YOXDUR, BaseEntity-nin
/// öz konvensiyasına görə) — FealiyyetJurnali-nin öz nav-property-li modelini
/// TƏKRARLAMIR, çünki UnitOfWork.Repository&lt;T&gt;() YALNIZ BaseEntity-dən törəyən
/// tiplər üçün işləyir (Clean Architecture-i pozan birbaşa DbContext inject
/// etmək əvəzinə, mövcud, artıq sınanmış yazma yolunu seçdik).
/// </summary>
public class AiIstifadeJurnali : BaseEntity
{
    public AiModulAdi Modul { get; set; }

    /// <summary>Qısa, insan-oxunan təsvir — sual mətni, fayl adı, sənəd növü və s. (kəsilmiş).</summary>
    public string? Aciqlama { get; set; }

    /// <summary>Çağırışda işlənən model adı (məs. "claude-opus-4-7").</summary>
    public string Model { get; set; } = "";

    /// <summary>Anthropic-in "usage.input_tokens" sahəsi — tapılmasa (uğursuz çağırış) NULL.</summary>
    public int? InputToken { get; set; }

    /// <summary>Anthropic-in "usage.output_tokens" sahəsi — tapılmasa (uğursuz çağırış) NULL.</summary>
    public int? OutputToken { get; set; }

    public bool Ugurlu { get; set; }

    /// <summary>Uğursuz olanda səbəb (HTTP status + Anthropic-in öz xəta mətni, qısaldılmış).</summary>
    public string? XetaMetni { get; set; }
}
