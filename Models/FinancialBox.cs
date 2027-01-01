using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Universal_server.Models
{
    public class FinancialBox
    {
        [Key]
        public int FinancialBoxId { get; set; }

        public FinancialClause? FinancialClause { get; set; }
        [ForeignKey(nameof(FinancialClause))]
        public int? FinancialClauseId { get; set; }

        public Business? Business { get; set; }
        [ForeignKey(nameof(Business))]
        public int? Business_id { get; set; }

        public GlobalOrder? GlobalOrder { get; set; }
        [ForeignKey(nameof(GlobalOrder))]
        public int? GlobalOrderId { get; set; }

        public Unit? Unit { get; set; }
        [ForeignKey(nameof(Unit))]
        public int? UnitId { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal? Quantity { get; set; }

        public Currency? Currency { get; set; }
        [ForeignKey(nameof(Currency))]
        public int? CurrencyId { get; set; }

        public CashAccount? CashAccount { get; set; }
        [ForeignKey(nameof(CashAccount))]
        public int? CashAccountId { get; set; }

        public decimal Amount { get; set; } // المبلغ 

        public TransactionType TransactionType { get; set; }
        public string? Details { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        // /////////////////////////

        public DateTime? DeliveredAt { get; set; }
        public DateTime? DriverSettledAt { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal? CollectedAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? NetAmount { get; set; }


        [Column(TypeName = "decimal(18,2)")]
        public decimal? DriverFee { get; set; }
        public bool InDeliveryCenter { get; set; } = false;
    }

    public enum TransactionType
    {
        Cost = 1,
        Sale = 2
    }
}
