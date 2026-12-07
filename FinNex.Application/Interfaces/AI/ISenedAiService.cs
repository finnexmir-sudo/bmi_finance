using FinNex.Application.DTOs.AI;

namespace FinNex.Application.Interfaces.AI;

public interface ISenedAiService
{
    Task<RiskAnalizResult> AnalyzeRiskAsync(string text, string fileName);
    Task<KonstruktorResult> ConstructDocumentAsync(
        string senedNovu, string musteriAd, int gecikmeGun, decimal meble, string? elaveMelumat,
        string? senedMovzusu, bool tercumeEdilsinmi, string? hedafDil, string? menbeMetn = null);
    Task<KonstruktorResult> OcrImageAsync(byte[] imageBytes, string mediaType, bool tercumeEdilsinmi, string hedafDil);
}
