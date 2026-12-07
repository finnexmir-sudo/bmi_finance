namespace FinNex.Domain.Entities.AI;

/// <summary>
/// AI (Anthropic) çağırışının HANSI modul/funksiya üçün olduğunu bildirir —
/// "AI İstifadə Jurnalı" (Admin → Sistem) siyahısının filtr açarıdır.
/// </summary>
public enum AiModulAdi
{
    /// <summary>Risk → Sənəd Analizi (yüklənmiş sənədin risk təhlili).</summary>
    SenedRiskTehlili = 1,

    /// <summary>Sənəd Konstruktoru — mətn/fayl mənbəyindən sənəd hazırlama (tərcümə daxil).</summary>
    SenedKonstruktoru = 2,

    /// <summary>Sənəd Konstruktoru — şəkildən OCR (mətn çıxarma).</summary>
    SenedOcr = 3,

    /// <summary>HR Məsləhətçi — kateqoriya təyini VƏ kontekstual sual-cavab.</summary>
    HRMeslehetci = 4,

    /// <summary>Daxili Maarifləndirmə — qayda/sənəd mətnindən sual qaralaması.</summary>
    Marif = 5,

    /// <summary>Gələn Mail — AI təhlili (xülasə/təsnifat).</summary>
    MailTehlili = 6,

    /// <summary>Gələn Mail — AI ilə cavab qaralaması hazırlama.</summary>
    MailCavabHazirlama = 7,
}
