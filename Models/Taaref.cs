using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Universal_server.Models
{
    public class Taaref
    {
        [Key]
        public int TaarefId { get; set; }
        public string? Description { get; set; }
        public Platform? Platform { get; set; }
        [ForeignKey(nameof(Platform))]
        public int? Platform_id { get; set; }
        public int? TariffType { get; set; }
        public bool IsActive { get; set; } = true ;




        public Business? Business { get; set; }
        [ForeignKey(nameof(Business))]
        public int? Business_id { get; set; }


        public Currency? Currency { get; set; }
        [ForeignKey(nameof(Currency))]
        public int? CurrencyId { get; set; }


        public Service? Service { get; set; }
        [ForeignKey(nameof(Service))]
        public int? Service_id { get; set; }

        public GlobalCustomer? GlobalCustomer { get; set; }
        [ForeignKey(nameof(GlobalCustomer))]
        public int? GlobalCustomerId { get; set; }


        public decimal? Tarrif { get; set; }

        public List<TariffDetails>? TariffDetails { get; set; }
    }
}
