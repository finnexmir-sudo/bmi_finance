using FinNex.Application.DTOs.AI;
using FinNex.Domain.Entities.AI;

namespace FinNex.Application.Interfaces.AI;

/// <summary>
/// Hər bir real Anthropic (AI) API çağırışını qeydə alır — Admin → "AI
/// İstifadə Jurnalı" siyahısının yazma tərəfi (07.12.2026).
///
/// ⚠️ ÇAĞIRAN TƏRƏF ÜÇÜN HEÇ VAXT İSTİSNA ATMIR — qeyd yazıla bilməsə belə,
/// bu, ƏSL AI çağırışının nəticəsini (işçiyə qaytarılan cavabı) POZMAMALIDIR.
/// Hər implementasiya öz xətasını daxili loglayıb sakitcə qayıtmalıdır.
/// </summary>
public interface IAiIstifadeJurnaliService
{
    /// <param name="modul">Hansı modul/funksiya çağırıb.</param>
    /// <param name="aciqlama">Qısa, insan-oxunan təsvir (sual mətni, fayl adı və s.) — avtomatik kəsilir.</param>
    /// <param name="model">İşlənən model adı (məs. "claude-opus-4-7").</param>
    /// <param name="ugurlu">Çağırış uğurla cavab aldımı.</param>
    /// <param name="inputToken">Anthropic-in "usage.input_tokens" sahəsi (tapılmasa null).</param>
    /// <param name="outputToken">Anthropic-in "usage.output_tokens" sahəsi (tapılmasa null).</param>
    /// <param name="xetaMetni">Uğursuz olanda səbəb (HTTP status/Anthropic xəta mətni) — avtomatik kəsilir.</param>
    Task QeydEtAsync(
        AiModulAdi modul,
        string? aciqlama,
        string model,
        bool ugurlu,
        int? inputToken = null,
        int? outputToken = null,
        string? xetaMetni = null);

    /// <summary>
    /// Admin → "AI İstifadə Jurnalı" siyahısının oxuma tərəfi — filtrlər +
    /// səhifələmə. İstifadəçi adı (YaradanIcraciId → AppUser) TOPLU axtarışla
    /// doldurulur, N+1 sorğu YOXDUR.
    /// </summary>
    Task<AiIstifadeJurnaliSiyahiDto> SiyahiGetirAsync(
        AiModulAdi? modul = null,
        string? istifadeci = null,
        bool? ugurlu = null,
        DateTime? basTarix = null,
        DateTime? sonTarix = null,
        int page = 1,
        int pageSize = 50);
}
