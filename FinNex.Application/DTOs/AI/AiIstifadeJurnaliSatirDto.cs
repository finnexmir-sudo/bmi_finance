using FinNex.Domain.Entities.AI;

namespace FinNex.Application.DTOs.AI;

/// <summary>Admin → "AI İstifadə Jurnalı" cədvəlinin bir sətri.</summary>
public class AiIstifadeJurnaliSatirDto
{
    public int Id { get; set; }
    public DateTime Tarix { get; set; }
    public AiModulAdi Modul { get; set; }
    public string ModulAdi => Modul.Etiket();
    public string? Aciqlama { get; set; }
    public string Model { get; set; } = "";
    public int? InputToken { get; set; }
    public int? OutputToken { get; set; }
    public bool Ugurlu { get; set; }
    public string? XetaMetni { get; set; }

    /// <summary>YaradanIcraciId-dən (AppUser.Id) toplu axtarışla doldurulur — tapılmasa (sistem/köhnə qeyd) null.</summary>
    public string? IstifadeciAdi { get; set; }
}
