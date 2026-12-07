namespace FinNex.Application.DTOs.AI;

/// <summary>Admin → "AI İstifadə Jurnalı" səhifəsinin bir səhifəlik nəticəsi.</summary>
public class AiIstifadeJurnaliSiyahiDto
{
    public List<AiIstifadeJurnaliSatirDto> Setirler { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int PageCount => PageSize <= 0 ? 1 : (int)Math.Ceiling(Total / (double)PageSize);
}
