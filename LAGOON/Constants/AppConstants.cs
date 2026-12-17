namespace LAGOON.Constants
{
    public static class AppConstants
    {
        public const string PupEmailDomain = "iskolarngbayan.pup.edu.ph";
        public const string StudentStaffRole = "Student/Staff";
        public const string VendorRole = "Vendor";
        public const string AdminPolicy = "AdminPolicy";
        public const string StudentStaffPolicy = "StudentStaffPolicy";

        // Shared polling interval across Vendor Queue & Customer Order Tracking (10 seconds)
        public const int OrderPollingIntervalMs = 10000;

        // Issue #19: Prescribed waiting period before a Ready order is eligible for No-Show cancellation
        public const int NoShowWaitingMinutes = 15;

        // Shared Order Lifecycle Statuses (Issues #15 & #19)
        public static class OrderStatus
        {
            public const string Pending = "Pending";
            public const string Preparing = "Preparing";
            public const string Ready = "Ready";
            public const string Completed = "Completed";
            public const string Rejected = "Rejected";
            public const string Cancelled = "Cancelled";
        }

        public const string AdminRole = "Admin";
        public const string ApprovedVendorPolicy = "ApprovedVendorPolicy";

        public static readonly string[] StallCategories = new[]
        {
    "Silog & Rice Meals",
    "Snacks & Street Food",
    "Beverages & Milktea",
    "Desserts & Pastries",
    "Others"
};

        public static class CancellationReasons
        {
            public const string NoShow = "No-Show";
        }
    }
}