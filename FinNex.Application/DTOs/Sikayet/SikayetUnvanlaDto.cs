namespace FinNex.Application.DTOs.Sikayet
{
    // PID şikayəti şöbəyə ünvanlayanda
    public class SikayetUnvanlaDto
    {
        public int SikayetId { get; set; }
        public int DepartamentId { get; set; }
        public string? TeyinQeyd { get; set; }
    }
}