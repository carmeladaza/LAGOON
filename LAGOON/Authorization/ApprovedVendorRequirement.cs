using System.Security.Claims;
using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace LAGOON.Authorization
{
    public class ApprovedVendorRequirement : IAuthorizationRequirement
    {
    }

    public class ApprovedVendorHandler : AuthorizationHandler<ApprovedVendorRequirement>
    {
        private readonly ApplicationDbContext _context;

        public ApprovedVendorHandler(ApplicationDbContext context)
        {
            _context = context;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context, ApprovedVendorRequirement requirement)
        {
            if (!context.User.IsInRole(AppConstants.VendorRole))
            {
                return;
            }

            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return;
            }

            bool approved = await _context.VendorApplications.AnyAsync(a =>
                a.UserId == userId && a.Status == VendorApplicationStatus.Approved);

            if (approved)
            {
                context.Succeed(requirement);
            }
        }
    }
}
