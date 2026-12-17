using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LAGOON.Constants;

namespace LAGOON.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(32)]
        public string ReferenceNumber { get; set; } = string.Empty;

        public int StallId { get; set; }

        [ForeignKey(nameof(StallId))]
        public Stall? Stall { get; set; }

        [Required]
        [MaxLength(120)]
        public string CustomerName { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? CustomerNotes { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal TotalAmount { get; set; }

        // Workflow: Pending -> Preparing / Rejected -> Ready -> Completed / Cancelled (No-Show)
        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = AppConstants.OrderStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Recorded when vendor transitions order from Preparing -> Ready (Issue #15)
        public DateTime? ReadyAt { get; set; }

        // Recorded when vendor cancels an eligible Ready order due to No-Show (Issue #19)
        [MaxLength(100)]
        public string? CancellationReason { get; set; }

        public DateTime? CancelledAt { get; set; }

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    }

    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        [ForeignKey(nameof(OrderId))]
        public Order? Order { get; set; }

        [Required]
        [MaxLength(120)]
        public string ProductName { get; set; } = string.Empty;

        public int Quantity { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal UnitPrice { get; set; }
    }
}