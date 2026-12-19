using LAGOON.Authorization;
using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Tests.TestHelpers;
using Microsoft.AspNetCore.Authorization;

namespace LAGOON.Tests.Rules;

[TestFixture]
public class ApprovedVendorHandlerTests
{
    private ApplicationDbContext _context = null!;

    [SetUp]
    public void SetUp()
    {
        _context = TestDb.CreateContext();
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    private async Task<bool> IsAllowed(ApplicationUser user, string role)
    {
        var requirement = new ApprovedVendorRequirement();
        var authContext = new AuthorizationHandlerContext(new[] { requirement }, TestDb.Principal(user, role), null);

        await new ApprovedVendorHandler(_context).HandleAsync(authContext);

        return authContext.HasSucceeded;
    }

    [Test]
    public async Task ApprovedVendor_IsAllowed()
    {
        var vendor = TestDb.AddUser(_context, "Nena Santos", AppConstants.VendorRole);
        TestDb.AddApplication(_context, vendor, "12", VendorApplicationStatus.Approved);

        Assert.That(await IsAllowed(vendor, AppConstants.VendorRole), Is.True);
    }

    [TestCase(VendorApplicationStatus.PendingApproval)]
    [TestCase(VendorApplicationStatus.Rejected)]
    public async Task VendorWithoutApproval_IsDenied(VendorApplicationStatus status)
    {
        var vendor = TestDb.AddUser(_context, "Nena Santos", AppConstants.VendorRole);
        TestDb.AddApplication(_context, vendor, "12", status);

        Assert.That(await IsAllowed(vendor, AppConstants.VendorRole), Is.False);
    }

    [Test]
    public async Task ApprovedApplicationButNotVendorRole_IsDenied()
    {
        var user = TestDb.AddUser(_context, "Nena Santos", AppConstants.StudentStaffRole);
        TestDb.AddApplication(_context, user, "12", VendorApplicationStatus.Approved);

        Assert.That(await IsAllowed(user, AppConstants.StudentStaffRole), Is.False);
    }

    [Test]
    public async Task VendorWithNoApplication_IsDenied()
    {
        var vendor = TestDb.AddUser(_context, "Nena Santos", AppConstants.VendorRole);

        Assert.That(await IsAllowed(vendor, AppConstants.VendorRole), Is.False);
    }
}
