using System.ComponentModel.DataAnnotations.Schema;

namespace Universal_server.Models.Helper_models
{
    public class TaareffDto
    {
        public int? PlatformId { get; set; }
        public int? BusinessId { get; set; }
        public int? CustomerId { get; set; }
        public int? CurrencyId { get; set; }
        public int? TariffType { get; set; }
        public int? ServiceId { get; set; }
        public decimal Tarrif { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
    }
}
