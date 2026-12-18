using LAGOON.Models;

namespace LAGOON.ViewModels
{
    public class VendorApplicationReviewViewModel
    {
        public int Id { get; set; }
        public string ApplicantName { get; set; } = "";
        public string Email { get; set; } = "";

        public string StallName { get; set; } = "";
        public string StallNumber { get; set; } = "";
        public string Category { get; set; } = "";
        public string Description { get; set; } = "";

        public VendorApplicationStatus Status { get; set; }
        public DateTime SubmittedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ExistingReviewNotes { get; set; }

        public List<string> EligibilityProblems { get; set; } = new();

        public string? ApprovalNotes { get; set; }
        public string? RejectionReason { get; set; }
    }

    public static class VendorApplicationStatusExtensions
    {
        public static string ToLabel(this VendorApplicationStatus status)
        {
            return status switch
            {
                VendorApplicationStatus.PendingApproval => "Pending Approval",
                VendorApplicationStatus.Approved => "Approved",
                VendorApplicationStatus.Rejected => "Rejected",
                _ => status.ToString()
            };
        }

        public static string ToBadgeClass(this VendorApplicationStatus status)
        {
            return status switch
            {
                VendorApplicationStatus.PendingApproval => "bg-warning text-dark",
                VendorApplicationStatus.Approved => "bg-success",
                VendorApplicationStatus.Rejected => "bg-danger",
                _ => "bg-secondary"
            };
        }
    }
}
