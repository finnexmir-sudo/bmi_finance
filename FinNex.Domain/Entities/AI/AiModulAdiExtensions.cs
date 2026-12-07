namespace FinNex.Domain.Entities.AI;

/// <summary>
/// AiModulAdi-nin insan-oxunan etiketi — TƏK mənbə, BİR NEÇƏ OXUYUCU
/// (Admin → "AI İstifadə Jurnalı" filtr dropdown-u + cədvəl sütunu).
/// </summary>
public static class AiModulAdiExtensions
{
    public static string Etiket(this AiModulAdi modul) => modul switch
    {
        AiModulAdi.SenedRiskTehlili   => "Risk → Sənəd Analizi",
        AiModulAdi.SenedKonstruktoru  => "Sənəd Konstruktoru",
        AiModulAdi.SenedOcr           => "Sənəd Konstruktoru — OCR",
        AiModulAdi.HRMeslehetci       => "HR Məsləhətçi",
        AiModulAdi.Marif              => "Daxili Maarifləndirmə",
        AiModulAdi.MailTehlili        => "Gələn Mail — AI təhlili",
        AiModulAdi.MailCavabHazirlama => "Gələn Mail — AI cavabı",
        _                             => modul.ToString()
    };
}
