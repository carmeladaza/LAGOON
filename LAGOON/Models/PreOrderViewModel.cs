using System.ComponentModel.DataAnnotations;

namespace LAGOON.Models
{
    public class PreOrderViewModel
    {
        public int StallId { get; set; }
        public string StallName { get; set; } = string.Empty;
        public string StallSubtitle { get; set; } = string.Empty;
        public bool IsStallOpen { get; set; }
        public List<PreOrderItemInput> Items { get; set; } = new();
    }

    public class PreOrderItemInput
    {
        public int MenuItemId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public bool IsAvailable { get; set; }

        [Range(0, 50, ErrorMessage = "Quantity must be between 0 and 50.")]
        public int Quantity { get; set; }
    }
}