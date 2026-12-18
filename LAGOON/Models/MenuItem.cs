using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LAGOON.Models
{
    public class MenuItem
    {
        public int Id { get; set; }

        public int StallId { get; set; }

        [ForeignKey(nameof(StallId))]
        public Stall? Stall { get; set; }

        [Required(ErrorMessage = "Item name is required.")]
        [MaxLength(100, ErrorMessage = "Item name cannot exceed 100 characters.")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(250, ErrorMessage = "Description cannot exceed 250 characters.")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Price is required.")]
        [Range(0.01, 100000.00, ErrorMessage = "Price must be greater than 0.")]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        public bool IsAvailable { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
    }
}