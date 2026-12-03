using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Fundwise.Models
{
    public class MiniAccount
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int AccountId { get; set; }

        [Required]
        [StringLength(60)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Tag { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Budget { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Balance { get; set; }

        public bool IsDeleted { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Parent account
        public Account Account { get; set; } = null!;

        public decimal Spent => Math.Max(0m, Budget - Balance);

        public decimal Remaining => Balance > 0 ? Balance : 0;

        public decimal Overspent => Balance < 0 ? -Balance : 0;

        public int PercentLeft =>
            Budget <= 0
                ? 0
                : (int)Math.Clamp(Math.Round(Remaining / Budget * 100), 0, 100);
    }
}
