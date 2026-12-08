using FinNex.Domain.Entities.HR;

namespace FinNex.Domain.Entities.Communication
{
    // Bir şikayət ünvanlanarkən şöbə-daxili KONKRET işçi(lər) seçilibsə, hər biri
    // üçün bir sətir (08.12.2026). Şikayətin heç bir sətri YOXDURSA — bildiriş
    // BÜTÜN şöbəyə gedir (bax SikayetService.HedefleriVeBildirisleriTetbiqEtAsync).
    // Yenidən ünvanlananda köhnə sətirlər yumşaq silinir, yeni seçimlə əvəzlənir.
    public class SikayetHedef : BaseEntity
    {
        public int SikayetId { get; set; }
        public Sikayet? Sikayet { get; set; }

        public int IsciId { get; set; }
        public Isci? Isci { get; set; }
    }
}
