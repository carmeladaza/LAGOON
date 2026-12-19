using LAGOON.Constants;
using LAGOON.Controllers;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Tests.TestHelpers;
using LAGOON.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Tests.Controllers;

[TestFixture]
public class AnnouncementControllerTests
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

    private AnnouncementController ControllerFor(ApplicationUser? user, string? role = null)
    {
        return TestDb.SignIn(new AnnouncementController(_context, TestDb.CreateUserManager(_context)), user, role);
    }

    private static AnnouncementInputViewModel Input()
    {
        return new AnnouncementInputViewModel { Title = "  Closed on Monday  ", Content = "  Holiday  " };
    }

    [Test]
    public async Task Index_ShowsOnlyPublishedNewestFirst()
    {
        _context.Announcements.AddRange(
            new Announcement { Title = "Old", Content = "x", PublisherUserId = "a", CreatedAtUtc = DateTime.UtcNow.AddDays(-2) },
            new Announcement { Title = "New", Content = "x", PublisherUserId = "a", CreatedAtUtc = DateTime.UtcNow },
            new Announcement { Title = "Hidden", Content = "x", PublisherUserId = "a", IsPublished = false });
        await _context.SaveChangesAsync();

        var result = await ControllerFor(null).Index() as ViewResult;

        var announcements = (List<Announcement>)result!.Model!;
        Assert.That(announcements.Select(a => a.Title), Is.EqualTo(new[] { "New", "Old" }));
    }

    [Test]
    public async Task CreateAdmin_Valid_PublishesAdminAnnouncement()
    {
        var admin = TestDb.AddUser(_context, "System Admin", AppConstants.AdminRole);

        var result = await ControllerFor(admin, AppConstants.AdminRole).CreateAdmin(Input());

        var saved = _context.Announcements.Single();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(saved.Title, Is.EqualTo("Closed on Monday"));
            Assert.That(saved.Content, Is.EqualTo("Holiday"));
            Assert.That(saved.SourceType, Is.EqualTo(AnnouncementSourceType.Admin));
            Assert.That(saved.PublisherUserId, Is.EqualTo(admin.Id));
            Assert.That(saved.StallId, Is.Null);
        });
    }

    [Test]
    public async Task CreateVendor_WithStall_PublishesForThatStall()
    {
        var vendor = TestDb.AddUser(_context, "Nena Santos", AppConstants.VendorRole);
        var stall = TestDb.AddStall(_context, vendor, "Kusina ni Aling Nena");

        await ControllerFor(vendor, AppConstants.VendorRole).CreateVendor(Input());

        var saved = _context.Announcements.Single();
        Assert.Multiple(() =>
        {
            Assert.That(saved.SourceType, Is.EqualTo(AnnouncementSourceType.Vendor));
            Assert.That(saved.StallId, Is.EqualTo(stall.Id));
        });
    }

    [Test]
    public async Task CreateVendor_WithoutStall_ShowsErrorAndSavesNothing()
    {
        var vendor = TestDb.AddUser(_context, "Nena Santos", AppConstants.VendorRole);
        var controller = ControllerFor(vendor, AppConstants.VendorRole);

        var result = await controller.CreateVendor(Input());

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(controller.ModelState.IsValid, Is.False);
            Assert.That(_context.Announcements.Count(), Is.Zero);
        });
    }
}
