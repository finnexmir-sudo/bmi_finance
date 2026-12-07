using FinNex.Domain.Entities.Communication;

namespace FinNex.Application.DTOs.Sikayet
{
    // Siyahı filtri (PID/şöbə ekranlarının hər ikisi işlədə bilər)
    public class SikayetFiltrDto
    {
        public int? DepartamentId { get; set; }
        public SikayetStatus? Status { get; set; }
        public DateTime? BasTarix { get; set; }
        public DateTime? SonTarix { get; set; }
        public string? Axtaris { get; set; } // ad/soyad, mətn üzrə
    }
}