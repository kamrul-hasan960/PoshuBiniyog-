
using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class AnimalDeathReport
    {
        public int Id { get; set; }

        public int AnimalId { get; set; }

        public Animal Animal { get; set; } = null!;

        public int InvestmentId { get; set; }

        public Investment Investment { get; set; } = null!;

        public DateTime DeathDate { get; set; }

        [Required]
        [StringLength(2000)]
        public string Circumstances { get; set; } = string.Empty;

        [StringLength(500)]
        public string? EvidenceImagePath { get; set; }

        public int ReportedById { get; set; }

        public User ReportedBy { get; set; } = null!;

        [Required]
        [StringLength(30)]
        public string ReviewStatus { get; set; } = "Pending";

        [StringLength(1000)]
        public string? DeterminedCause { get; set; }

        [StringLength(30)]
        public string? ResponsibleParty { get; set; }

        [StringLength(2000)]
        public string? DecisionReason { get; set; }

        public int? ReviewedById { get; set; }

        public User? ReviewedBy { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public decimal VerifiedLossAmount { get; set; }

        public decimal AmountRepaid { get; set; }

        public decimal OutstandingAmount { get; set; }
    }
}
