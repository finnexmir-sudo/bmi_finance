using FinNex.Domain.Entities.Communication;

namespace FinNex.Application.DTOs.Sikayet
{
    public class SikayetEditDto
    {
        public int Id { get; set; }

        public string MusteriAdSoyad { get; set; } = "";
        public string? MusteriTelefon { get; set; }
        public string? MusteriEmail { get; set; }
        public string? MusteriUnvan { get; set; }

        public string Metn { get; set; } = "";
        public SikayetKanali Kanali { get; set; }
        public DateTime DaxilOlmaTarixi { get; set; }
    }
}