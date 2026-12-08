namespace FinNex.Application.DTOs.Sikayet
{
    // PID şikayəti şöbəyə ünvanlayanda
    public class SikayetUnvanlaDto
    {
        public int SikayetId { get; set; }
        public int DepartamentId { get; set; }
        public string? TeyinQeyd { get; set; }

        // Şöbədən KONKRET işçi(lər) — boş/null qalsa bildiriş BÜTÜN şöbəyə gedir,
        // dolu olsa YALNIZ onlara (08.12.2026, bax SikayetHedef).
        public List<int>? HedefIsciIdleri { get; set; }
    }
}