using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LAGOON.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public int MenuItemId { get; set; }

        [Required]
        [StringLength(120)]
        public string ProductName { get; set; } = string.Empty;

        // Snapshot of unit price at order submission time so later price changes do not alter history
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Range(1, 50)]
        public int Quantity { get; set; }

        [NotMapped]
        public decimal Subtotal => UnitPrice * Quantity;
    }
}