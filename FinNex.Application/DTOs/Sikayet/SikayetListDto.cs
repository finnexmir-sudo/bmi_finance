using FinNex.Domain.Entities.Communication;

namespace FinNex.Application.DTOs.Sikayet
{
    // Siyahı sətri (PID-in "hamısı", şöbənin "mənim növbəm")
    public class SikayetListDto
    {
        public int Id { get; set; }
        public string MusteriAdSoyad { get; set; } = "";
        public SikayetKanali Kanali { get; set; }
        public DateTime DaxilOlmaTarixi { get; set; }
        public SikayetStatus Status { get; set; }
        public string? DepartamentAdi { get; set; }
        public string? TeyinEdenAdi { get; set; }
    }
}