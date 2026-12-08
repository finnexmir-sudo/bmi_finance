using FinNex.Domain.Entities.Communication;

namespace FinNex.Application.DTOs.Sikayet
{
    // Tam detal ekranı
    public class SikayetDetailDto
    {
        public int Id { get; set; }
        public string MusteriAdSoyad { get; set; } = "";
        public string? MusteriTelefon { get; set; }
        public string? MusteriEmail { get; set; }
        public string? MusteriUnvan { get; set; }
        public string Metn { get; set; } = "";
        public SikayetKanali Kanali { get; set; }
        public DateTime DaxilOlmaTarixi { get; set; }
        public int? TapshiriqId { get; set; }
        public SikayetStatus Status { get; set; }

        public int? DepartamentId { get; set; }
        public string? DepartamentAdi { get; set; }
        public string? TeyinEdenAdi { get; set; }
        public DateTime? TeyinTarixi { get; set; }
        public string? TeyinQeyd { get; set; }

        // Ünvanlama anında konkret işçi(lər) seçilibsə onların adları — boşdursa
        // "Bütün şöbə" sayılır (08.12.2026, bax SikayetHedef).
        public List<string> HedefAdlari { get; set; } = new();
        public List<int> HedefIsciIdleri { get; set; } = new();

        public string? NeticeYazanAdi { get; set; }
        public DateTime? NeticeTarixi { get; set; }
        public string? Netice { get; set; }

        public List<SikayetSenedDto> Sendeler { get; set; } = new();
    }
}