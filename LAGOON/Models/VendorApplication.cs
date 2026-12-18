using System.ComponentModel;

namespace LAGOON.Models
{
    public enum VendorApplicationStatus
    {
        PendingApproval,
        Approved,
        Rejected 
    }
    public class VendorApplication
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        public ApplicationUser? User { get; set; }


        public string StallName { get; set; } = "";
        public string StallNumber { get; set; } = "";
        public string Category { get; set; } = "";
        public string Description { get; set; } = "";

        public VendorApplicationStatus Status { get; set; } = VendorApplicationStatus.PendingApproval;
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        //code after issue 21 (system admin review)
        public DateTime? ReviewedAt {  get; set; } 
        public string? ReviewNotes { get; set; }

    }
}
