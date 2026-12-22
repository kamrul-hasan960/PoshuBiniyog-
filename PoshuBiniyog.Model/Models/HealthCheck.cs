
using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class HealthCheck
    {
        public int Id { get; set; }

        public int AnimalId { get; set; }

        public Animal Animal { get; set; } = null!;

        public int InvestmentId { get; set; }

        public Investment Investment { get; set; } = null!;

        public DateTime CheckDate { get; set; }

        [Required]
        [StringLength(1000)]
        public string Findings { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? RecommendedFollowUp { get; set; }

        [StringLength(100)]
        public string? VeterinarianName { get; set; }

        public int RecordedById { get; set; }

        public User RecordedBy { get; set; } = null!;

        [StringLength(500)]
        public string? ReportImagePath { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
