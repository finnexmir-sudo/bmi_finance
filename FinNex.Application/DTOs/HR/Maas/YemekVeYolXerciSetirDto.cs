namespace FinNex.Application.DTOs.HR.Maas
{
    public class YemekVeYolXerciSetirDto
    {
        public int Id { get; set; } // bu isciID ni nezerde tutur.
        public string AdSoyad { get; set; } = "";
        public decimal YemekMeblegi { get; set; }
        public decimal YolMeblegi { get; set; }
        public bool Kilidli { get; set; }
    }
    public class YemekXerciHesablamaDto
    {
        public int IsGunSayi { get; set; }
        public decimal GundelikLimit { get; set; }
        public decimal AzadLimit { get; set; }      // IsGunSayi × GundelikLimit
        public decimal YemekAzadHisse { get; set; }       // Min(YemekMeblegi, AzadLimit)
        public decimal YemekVergiliHisse { get; set; }
        public decimal CemYolMeblegi { get; set; }
        public decimal CemYemekMeblegi { get; set; }
        public decimal CemVergiliMebleg { get; set; }    
    }
}
