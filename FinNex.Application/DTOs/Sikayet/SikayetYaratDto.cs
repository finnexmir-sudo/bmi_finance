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

        // Yaradılma anında departament seçilsə, ayrıca "Ünvanla" addımına ehtiyac
        // qalmadan şikayət birbaşa ünvanlanmış kimi yaradılır — HƏR İKİSİ İSTƏYƏ BAĞLIDIR,
        // boş qalsa köhnə iki-addımlı axın (əvvəl yarat, sonra Detail-dən ünvanla) işləyir.
        public int? DepartamentId { get; set; }
        public string? TeyinQeyd { get; set; }

        // Departament seçilibsə, həmin şöbədən KONKRET işçi(lər) — boş/null qalsa
        // (08.12.2026) bildiriş BÜTÜN şöbəyə gedir, bax SikayetHedef.
        public List<int>? HedefIsciIdleri { get; set; }
    }
}