using FinNex.Domain.Entities.Communication;

namespace FinNex.Application.DTOs.Sikayet
{
    // PID yeni şikayət qeydə alanda (şəxsən/telefon/mail-dən)
    public class SikayetYaratDto
    {
        public string MusteriAdSoyad { get; set; } = "";
        public string? MusteriTelefon { get; set; }
        public string? MusteriEmail { get; set; }
        public string? MusteriUnvan { get; set; }

        public string Metn { get; set; } = "";
        public SikayetKanali Kanali { get; set; }
        public DateTime DaxilOlmaTarixi { get; set; } = DateTime.Now;

        public int? TapshiriqId { get; set; }
    }
}