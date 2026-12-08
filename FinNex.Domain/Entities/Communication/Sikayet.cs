using FinNex.Domain.Entities.HR;
using FinNex.Domain.Entities.Structure;

namespace FinNex.Domain.Entities.Communication
{
    public class Sikayet : BaseEntity
    {
        // Şikayətçi — sistemdə Isci DEYİL, kənar müştəri/şəxsdir
        public string MusteriAdSoyad { get; set; } = "";
        public string? MusteriTelefon { get; set; }
        public string? MusteriEmail { get; set; }
        public string? MusteriUnvan { get; set; }

        public string Metn { get; set; } = "";
        public SikayetKanali Kanali { get; set; }

        // Real daxil olma tarixi — BaseEntity.YaradilmaTarixi-dən FƏRQLİDİR, əl ilə dəyişilə bilər
        // (mail-dən gəlibsə, mailin öz tarixi bura yazılır)
        public DateTime DaxilOlmaTarixi { get; set; } = DateTime.Now;

        // Mail → Tapşırıq → "Şikayət yarat" axınından gəlibsə, bura bağlanır
        public int? TapshiriqId { get; set; }
        public Tapshiriq? Tapshiriq { get; set; }

        public SikayetStatus Status { get; set; } = SikayetStatus.Yeni;

        // PID-in ÜNVANLAMA addımı
        public int? TeyinEdenIsciId { get; set; }
        public Isci? TeyinEdenIsci { get; set; }
        public DateTime? TeyinTarixi { get; set; }
        public int? DepartamentId { get; set; }
        public Departament? Departament { get; set; }
        public string? TeyinQeyd { get; set; }

        // Şöbənin NƏTİCƏ addımı
        public int? NeticeYazanIsciId { get; set; }
        public Isci? NeticeYazanIsci { get; set; }
        public DateTime? NeticeTarixi { get; set; }
        public string? Netice { get; set; }

        public ICollection<SikayetSened> Sendeler { get; set; } = new List<SikayetSened>();

        // Ünvanlama anında konkret işçi(lər) seçilibsə (08.12.2026) — boşdursa
        // bütün şöbəyə bildiriş gedir, bax SikayetService.HedefleriVeBildirisleriTetbiqEtAsync
        public ICollection<SikayetHedef> Hedefler { get; set; } = new List<SikayetHedef>();
    }

    public enum SikayetKanali
    {
        Mail = 1,
        Mektub = 2,
        Telefon = 3,
        Sexsen = 4
    }

    public enum SikayetStatus
    {
        Yeni = 1,          // PID hələ baxmayıb
        Unvanlandi = 2,    // PID şöbəyə yönləndirib
        Baxilir = 3,       // şöbə işləyir
        Neticelendi = 4,   // şöbə nəticə yazıb, bağlanıb
        Redd = 5           // əsassız/təkrar sayılıb bağlanıb
    }
}