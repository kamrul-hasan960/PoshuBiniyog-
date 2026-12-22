
using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class AnimalExpense
    {
        public int Id { get; set; }

        public int InvestmentId { get; set; }

        public Investment Investment { get; set; } = null!;

        [Required]
        [StringLength(50)]
        public string ExpenseCategory { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        public string Description { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public DateTime ExpenseDate { get; set; } = DateTime.Now;

        public DateTime BillingMonth { get; set; }

        public int SubmittedById { get; set; }

        public User SubmittedBy { get; set; } = null!;

        [StringLength(500)]
        public string? ReceiptImagePath { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public DateTime? ApprovedAt { get; set; }
    }
}
