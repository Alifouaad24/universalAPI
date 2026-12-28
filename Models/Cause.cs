using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Universal_server.Models
{
    public class Cause
    {
        [Key]
        public int CauseId { get; set; }
        public string CauseName { get; set; }

        public Service? Service { get; set; }
        [ForeignKey(nameof(Service))]
        public int? Service_id { get; set; }

    }
}
