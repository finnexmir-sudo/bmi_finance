using FinNex.Domain.Entities;

namespace FinNex.Application.Interfaces;

public interface ISistemAyarService
{
    Task<SistemAyar> GetirAsync();

    /// <summary>
    /// BMI Partner (bmibaku.az) sinxronizasiyasının kursorunu irəli aparır — 14.12.2026.
    /// Yalnız BmiPartnerSonKreditId sütununu yeniləyir, qalan ayarlara toxunmur.
    /// </summary>
    Task BmiPartnerKursoruYenileAsync(long sonKreditId);
}
