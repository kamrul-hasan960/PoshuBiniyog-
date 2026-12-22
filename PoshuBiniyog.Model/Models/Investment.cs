using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class Investment
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue)]
        public int InvestorId { get; set; }

        public User Investor { get; set; } = null!;

        [Range(1, int.MaxValue)]
        public int AnimalId { get; set; }

        public Animal Animal { get; set; } = null!;

        [Range(1, int.MaxValue)]
        public int RearingCycleNumber { get; set; } = 1;

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal PurchasePrice { get; set; }

        public DateTime InvestmentDate { get; set; } = DateTime.Now;

        public bool TermsAccepted { get; set; }

        public DateTime? TermsAcceptedAt { get; set; }

        [Range(typeof(decimal), "0", "100")]
        public decimal InvestorProfitShare { get; set; } = 60;

        [Range(typeof(decimal), "0", "100")]
        public decimal FarmerProfitShare { get; set; } = 40;

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Active";
    }
}