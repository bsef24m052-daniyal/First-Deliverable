
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Fundwise.Models
{
    public class BankTransaction
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public int AccountId { get; set; }

        public int? MiniAccountId { get; set; }

        [Required]
        [StringLength(20)]
        public string Type { get; set; } = string.Empty;

        public bool IsCredit { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [StringLength(120)]
        public string? Counterparty { get; set; }

        [StringLength(40)]
        public string? Reference { get; set; }

        [StringLength(40)]
        public string? Category { get; set; }

        [StringLength(200)]
        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public Account Account { get; set; } = null!;

        public MiniAccount? MiniAccount { get; set; }
        public string? MiniAccountName { get; set; }
        public string Title =>
    Type switch
    {
        TxnTypes.Send => "Sent to " + (string.IsNullOrWhiteSpace(Counterparty) ? Reference : Counterparty),
        TxnTypes.Receive => string.IsNullOrWhiteSpace(Counterparty) ? "Money received" : "Received - " + Counterparty,
        TxnTypes.Bill => "Bill payment - " + Category,
        TxnTypes.TopUp => "Mobile top up - " + Category,
        _ => Type
    };
        public string IconClass =>
    Type switch
    {
        TxnTypes.Send => "bi-send",
        TxnTypes.Receive => "bi-box-arrow-in-down",
        TxnTypes.Bill => "bi-receipt",
        TxnTypes.TopUp => "bi-phone",
        _ => "bi-cash"
    };
    }
}
