namespace FinNex.Domain.Entities.HR
{
    public class YemekVeYolXerci : BaseEntity
    {
        public int IsciId { get; set; }
        public Isci Isci { get; set; } = null!;
        public int Il { get; set; }
        public int Ay { get; set; }
        
        public decimal YemekMeblegi { get; set; }
        public decimal YolMeblegi { get; set; }
    }
}