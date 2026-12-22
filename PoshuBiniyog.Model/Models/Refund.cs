
using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class Refund
    {
        public int Id { get; set; }

        public int InvestmentId { get; set; }

        public Investment Investment { get; set; } = null!;

        public int? SettlementId { get; set; }

        public Settlement? Settlement { get; set; }

        public decimal RefundAmount { get; set; }

        [Required]
        [StringLength(200)]
        public string Reason { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string PaymentMethod { get; set; } = string.Empty;

        [StringLength(100)]
        public string? TransactionReference { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public DateTime RefundDate { get; set; } = DateTime.Now;

        public int? ProcessedById { get; set; }

        public User? ProcessedBy { get; set; }

        public DateTime? ProcessedAt { get; set; }
    }
}
