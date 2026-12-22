
using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class AnimalSale
    {
        public int Id { get; set; }

        public int AnimalId { get; set; }

        public Animal Animal { get; set; } = null!;

        public int InvestmentId { get; set; }

        public Investment Investment { get; set; } = null!;

        public decimal PurchasePrice { get; set; }

        public decimal TotalCareExpenses { get; set; }

        public decimal SellingPrice { get; set; }

        public decimal NetProfit { get; set; }

        public DateTime SaleDate { get; set; }

        [Required]
        [StringLength(150)]
        public string BuyerName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public int ReportedById { get; set; }

        public User ReportedBy { get; set; } = null!;

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public int? ApprovedById { get; set; }

        public User? ApprovedBy { get; set; }

        public DateTime? ApprovedAt { get; set; }
    }
}
