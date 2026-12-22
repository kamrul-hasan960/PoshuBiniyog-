
using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class Settlement
    {
        public int Id { get; set; }

        public int InvestmentId { get; set; }

        public Investment Investment { get; set; } = null!;

        public int? AnimalSaleId { get; set; }

        public AnimalSale? AnimalSale { get; set; }

        public int? AnimalDeathReportId { get; set; }

        public AnimalDeathReport? AnimalDeathReport { get; set; }

        public decimal PurchaseCost { get; set; }

        public decimal TotalCareExpenses { get; set; }

        public decimal SaleAmount { get; set; }

        public decimal NetProfit { get; set; }

        public decimal InvestorCapitalReturn { get; set; }

        public decimal InvestorProfit { get; set; }

        public decimal FarmerProfit { get; set; }

        public decimal InvestorLoss { get; set; }

        public decimal FarmerReimbursement { get; set; }

        public decimal UnspentFundsReturn { get; set; }

        public decimal TotalInvestorReceivable { get; set; }

        public decimal AmountPaid { get; set; }

        public decimal OutstandingAmount { get; set; }

        [Required]
        [StringLength(30)]
        public string SettlementType { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public int? ApprovedById { get; set; }

        public User? ApprovedBy { get; set; }

        public DateTime? ApprovedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
