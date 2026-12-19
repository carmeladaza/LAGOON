using LAGOON.Constants;
using LAGOON.Controllers;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Services;
using LAGOON.Tests.TestHelpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Tests.Controllers;

[TestFixture]
public class AdminControllerTests
{
    private ApplicationDbContext _context = null!;
    private UserManager<ApplicationUser> _userManager = null!;
    private AdminController _controller = null!;
    private ApplicationUser _applicant = null!;

    [SetUp]
    public void SetUp()
    {
        _context = TestDb.CreateContext();
        _userManager = TestDb.CreateUserManager(_context);
        var admin = TestDb.AddUser(_context, "System Admin", AppConstants.AdminRole);
        _applicant = TestDb.AddUser(_context, "Nena Santos");
        _controller = TestDb.SignIn(new AdminController(_context, _userManager, new ActivityPostStore(_context)), admin, AppConstants.AdminRole);
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
        _userManager.Dispose();
        _context.Dispose();
    }

    [Test]
    public async Task Approve_ConfirmedApplication_ApprovesAndGrantsVendorRole()
    {
        var application = TestDb.AddApplication(_context, _applicant, "12");

        var result = await _controller.Approve(application.Id, "  Verified  ", eligibilityConfirmed: true);

        Assert.Multiple(async () =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(application.Status, Is.EqualTo(VendorApplicationStatus.Approved));
            Assert.That(application.ReviewNotes, Is.EqualTo("Verified"));
            Assert.That(application.ReviewedAt, Is.Not.Null);
            Assert.That(await _userManager.IsInRoleAsync(_applicant, AppConstants.VendorRole), Is.True);
        });
    }

    [Test]
    public async Task Approve_WithoutEligibilityConfirmation_StaysPending()
    {
        var application = TestDb.AddApplication(_context, _applicant, "12");

        var result = await _controller.Approve(application.Id, null, eligibilityConfirmed: false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(_controller.ModelState.IsValid, Is.False);
            Assert.That(application.Status, Is.EqualTo(VendorApplicationStatus.PendingApproval));
        });
    }

    [Test]
    public async Task Approve_StallAlreadyOwnedByApprovedVendor_StaysPending()
    {
        TestDb.AddApplication(_context, TestDb.AddUser(_context, "Ana Reyes"), "12", VendorApplicationStatus.Approved);
        var application = TestDb.AddApplication(_context, _applicant, "12");

        await _controller.Approve(application.Id, null, eligibilityConfirmed: true);

        Assert.Multiple(() =>
        {
            Assert.That(application.Status, Is.EqualTo(VendorApplicationStatus.PendingApproval));
            Assert.That(_controller.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage),
                Has.Some.Contains("already belongs to an approved vendor"));
        });
    }

    [Test]
    public async Task Approve_CategoryNotInList_StaysPending()
    {
        var application = TestDb.AddApplication(_context, _applicant, "12", category: "Electronics");

        await _controller.Approve(application.Id, null, eligibilityConfirmed: true);

        Assert.That(application.Status, Is.EqualTo(VendorApplicationStatus.PendingApproval));
    }

    [Test]
    public async Task Approve_NotesTooLong_StaysPending()
    {
        var application = TestDb.AddApplication(_context, _applicant, "12");

        await _controller.Approve(application.Id, new string('a', 501), eligibilityConfirmed: true);

        Assert.That(application.Status, Is.EqualTo(VendorApplicationStatus.PendingApproval));
    }

    [TestCase(VendorApplicationStatus.Approved)]
    [TestCase(VendorApplicationStatus.Rejected)]
    public async Task Approve_AlreadyReviewed_ShowsError(VendorApplicationStatus status)
    {
        var application = TestDb.AddApplication(_context, _applicant, "12", status);

        var result = await _controller.Approve(application.Id, null, eligibilityConfirmed: true);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(_controller.TempData["ErrorMessage"], Is.EqualTo("This application has already been reviewed."));
            Assert.That(application.Status, Is.EqualTo(status));
        });
    }

    [Test]
    public async Task Approve_UnknownApplication_ReturnsNotFound()
    {
        var result = await _controller.Approve(999, null, eligibilityConfirmed: true);

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task Reject_WithReason_RejectsApplication()
    {
        var application = TestDb.AddApplication(_context, _applicant, "12");

        var result = await _controller.Reject(application.Id, "  Not a Lagoon stall owner  ");

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(application.Status, Is.EqualTo(VendorApplicationStatus.Rejected));
            Assert.That(application.ReviewNotes, Is.EqualTo("Not a Lagoon stall owner"));
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task Reject_WithoutReason_StaysPending(string? reason)
    {
        var application = TestDb.AddApplication(_context, _applicant, "12");

        var result = await _controller.Reject(application.Id, reason);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(application.Status, Is.EqualTo(VendorApplicationStatus.PendingApproval));
        });
    }

    [Test]
    public async Task Reject_UserWithVendorRole_LosesVendorRole()
    {
        await _userManager.AddToRoleAsync(_applicant, AppConstants.VendorRole);
        var application = TestDb.AddApplication(_context, _applicant, "12");

        await _controller.Reject(application.Id, "Duplicate application");

        Assert.That(await _userManager.IsInRoleAsync(_applicant, AppConstants.VendorRole), Is.False);
    }

    [Test]
    public void ApprovePost_FuturePost_IsApproved()
    {
        var store = new ActivityPostStore(_context);
        var post = store.Add(new ActivityPost
        {
            Title = "Org Fair", PostedByName = "CS Society", PostType = "Event", Description = "Booths",
            Date = DateTime.Today.AddDays(2), Time = new TimeSpan(9, 0, 0), Location = "Lagoon", SubmitterId = "student-1"
        });

        _controller.ApprovePost(post.Id);

        Assert.That(store.Find(post.Id)!.Status, Is.EqualTo(ActivityPostStatus.Approved));
    }

    [Test]
    public void ApprovePost_PastPost_StaysPending()
    {
        var store = new ActivityPostStore(_context);
        var post = store.Add(new ActivityPost
        {
            Title = "Org Fair", PostedByName = "CS Society", PostType = "Event", Description = "Booths",
            Date = DateTime.Today.AddDays(-2), Time = new TimeSpan(9, 0, 0), Location = "Lagoon", SubmitterId = "student-1"
        });

        _controller.ApprovePost(post.Id);

        Assert.Multiple(() =>
        {
            Assert.That(store.Find(post.Id)!.Status, Is.EqualTo(ActivityPostStatus.PendingApproval));
            Assert.That(_controller.TempData["ErrorMessage"], Is.Not.Null);
        });
    }

    [Test]
    public void RejectPost_UnknownPost_ReturnsNotFound()
    {
        var result = _controller.RejectPost(Guid.NewGuid());

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }
}
