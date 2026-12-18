namespace LAGOON.ViewModels
{
    public class AdminDashboardViewModel
    {
        public string AdminName { get; set; } = "";

        public int PendingVendorApplications { get; set; }
        public int ApprovedVendors { get; set; }
        public int RejectedVendorApplications { get; set; }

        public int PendingPosts { get; set; }
        public int Announcements { get; set; }
    }
}
