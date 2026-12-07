namespace FinNex.Application.DTOs.Sikayet
{
    public class SikayetSenedDto
    {
        public int Id { get; set; }
        public string FaylAdi { get; set; } = "";
        public string FaylYolu { get; set; } = "";
        public string YukleyenAdi { get; set; } = "";
        public DateTime YaradilmaTarixi { get; set; }
    }
}