namespace FinNex.Application.DTOs.Muhasibat
{
    public class IriEmanetciSatirDto
    {
        public DateTime Tarix { get; set; }
        public string Regnom { get; set; } = "";
        public string Ad { get; set; } = "";
        public decimal ValyutaAzn { get; set; } 
        public decimal ValyutaUsdznEkvivalenti { get; set; } 
        public decimal ValyutaDigerznEkvivalenti { get; set; } 
        public decimal UmumiAznEkvivalenti { get; set; } 
    }
}
