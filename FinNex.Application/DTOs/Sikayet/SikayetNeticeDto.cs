using FinNex.Domain.Entities.Communication;

namespace FinNex.Application.DTOs.Sikayet
{
    // Şöbə nəticəni yazanda
    public class SikayetNeticeDto
    {
        public int SikayetId { get; set; }
        public string Netice { get; set; } = "";
        public SikayetStatus Status { get; set; } // Neticelendi və ya Redd
    }
}