namespace LAGOON.Constants
{
    public static class AppConstants
    {
        public const string PupEmailDomain = "iskolarngbayan.pup.edu.ph";
        public const string StudentStaffRole = "Student/Staff";
        public const string VendorRole = "Vendor";
        public const string AdminRole = "Admin";

        public const string StudentStaffPolicy = "StudentStaffOnly";
        public const string ApprovedVendorPolicy = "ApprovedVendorOnly";
        public const string AdminPolicy = "AdminOnly";

        public const int PhilippineUtcOffsetHours = 8;
        public const int OrderPollingIntervalMs = 10000;
        public const int NoShowWaitingMinutes = 15;

        public static readonly string[] StallCategories = { "Meals", "Beverages", "Desserts" };

        public static class OrderStatus
        {
            public const string Pending = "Pending";
            public const string Preparing = "Preparing";
            public const string Ready = "Ready";
            public const string Completed = "Completed";
            public const string Rejected = "Rejected";
            public const string Cancelled = "Cancelled";
        }

        public static class CancellationReasons
        {
            public const string NoShow = "No-Show";
        }
    }
}
