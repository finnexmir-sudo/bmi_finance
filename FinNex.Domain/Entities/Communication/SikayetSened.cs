using FinNex.Domain.Entities.HR;

namespace FinNex.Domain.Entities.Communication
{
    public class SikayetSened : BaseEntity
    {
        public int SikayetId { get; set; }
        public Sikayet Sikayet { get; set; } = null!;

        public string FaylAdi { get; set; } = "";
        // DMS qaydasına uyğun: C:\FinNex_DMS\sikayetler\... — yalnız NİSBİ yol saxlanılır
        public string FaylYolu { get; set; } = "";

        public int YukleyenIsciId { get; set; }
        public Isci YukleyenIsci { get; set; } = null!;
    }
}