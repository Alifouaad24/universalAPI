using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Universal_server.Models
{
    public class FinancialClause
    {
        [Key]
        public int FinancialClauseId { get; set; }

        [Required]
        public string description { get; set; }
        public Service? Service { get; set; }
        [ForeignKey(nameof(Service))]
        public int? Service_id { get; set; }
    }
}
