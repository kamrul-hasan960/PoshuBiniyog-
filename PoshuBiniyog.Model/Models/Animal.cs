using System.ComponentModel.DataAnnotations;

namespace PoshuBiniyog.Model.Models
{
    public class Animal
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Animal code is required.")]
        [StringLength(50)]
        public string AnimalCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Animal type is required.")]
        [StringLength(30)]
        public string AnimalType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Breed is required.")]
        [StringLength(100)]
        public string Breed { get; set; } = string.Empty;

        [Range(0, 600, ErrorMessage = "Invalid animal age.")]
        public int AgeInMonths { get; set; }

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal WeightInKg { get; set; }

        [Required(ErrorMessage = "Gender is required.")]
        [RegularExpression("^(Male|Female)$",
            ErrorMessage = "Select Male or Female.")]
        [StringLength(20)]
        public string Gender { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "999999999")]
        public decimal PurchasePrice { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal EstimatedMonthlyCost { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(300)]
        public string? ImagePath { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Available";

        public int? FarmOwnerId { get; set; }

        public User? FarmOwner { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}