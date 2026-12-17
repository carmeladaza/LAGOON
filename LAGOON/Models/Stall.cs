using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LAGOON.Models
{
    public class Stall
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        public bool IsOpen { get; set; } = true;

        public bool IsApproved { get; set; } = false;

        // Links the stall directly to the authenticated Vendor user
        [Required]
        public string OwnerUserId { get; set; } = string.Empty;

        [ForeignKey(nameof(OwnerUserId))]
        public ApplicationUser? OwnerUser { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}