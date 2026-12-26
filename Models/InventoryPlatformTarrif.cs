using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace Universal_server.Models
{
    public class InventoryPlatformTarrif
    {
        public int InventoryPlatformTarrifId { get; set; }

        [JsonIgnore]
        public Inventory? Inventory { get; set; }
        [ForeignKey(nameof(Inventory))]
        public int? Inventory_id { get; set; }

        public Taaref? Taaref { get; set; }
        [ForeignKey(nameof(Taaref))]
        public int? TaarefId { get; set; }

        public decimal? Price { get; set; }
    }
}
