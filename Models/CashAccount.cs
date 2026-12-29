using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Universal_server.Models
{
    public class CashAccount
    {
        [Key]
        public int CashAccountId { get; set; }
        public string CashAccountName { get; set; }
        public Business? Business { get; set; }
        [ForeignKey(nameof(Business))]
        public int? Business_id { get; set; }
    }
}
