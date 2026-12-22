
using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class Payment
    {
        public int Id { get; set; }

        public int InvestmentId { get; set; }

        public Investment Investment { get; set; } = null!;

        public int? ExpenseId { get; set; }

        public AnimalExpense? Expense { get; set; }

        [Required]
        [StringLength(30)]
        public string PaymentType { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        [Required]
        [StringLength(50)]
        public string PaymentMethod { get; set; } = string.Empty;

        [StringLength(100)]
        public string? TransactionReference { get; set; }

        public DateTime PaymentDate { get; set; } = DateTime.Now;

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public int? VerifiedById { get; set; }

        public User? VerifiedBy { get; set; }

        public DateTime? VerifiedAt { get; set; }
    }
}
