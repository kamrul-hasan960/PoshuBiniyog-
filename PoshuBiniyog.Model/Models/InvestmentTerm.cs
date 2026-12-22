using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class InvestmentTerm
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue)]
        public int InvestmentId { get; set; }

        public Investment Investment { get; set; } = null!;

        [Range(1, int.MaxValue)]
        public int Version { get; set; } = 1;

        [Required]
        [StringLength(2000)]
        public string TermsAndConditions { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "100")]
        public decimal InvestorProfitShare { get; set; } = 60;

        [Range(typeof(decimal), "0", "100")]
        public decimal FarmerProfitShare { get; set; } = 40;

        [Range(1, 120)]
        public int MinimumInvestmentMonths { get; set; } = 6;

        public bool EarlyWithdrawalAllowed { get; set; } = false;

        public bool IsAccepted { get; set; }

        public DateTime? AcceptedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}