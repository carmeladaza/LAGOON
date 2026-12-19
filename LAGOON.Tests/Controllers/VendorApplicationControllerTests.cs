using LAGOON.Controllers;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Tests.TestHelpers;
using LAGOON.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Tests.Controllers;

[TestFixture]
public class VendorApplicationControllerTests
{
    private ApplicationDbContext _context = null!;
    private UserManager<ApplicationUser> _userManager = null!;
    private VendorApplicationController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _context = TestDb.CreateContext();
        _userManager = TestDb.CreateUserManager(_context);
        _controller = TestDb.SignIn(new VendorApplicationController(_userManager, _context), null);
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
        _userManager.Dispose();
        _context.Dispose();
    }

    private static VendorApplicationViewModel ValidForm(string email = "nena@gmail.com", string stallNumber = "12")
    {
        return new VendorApplicationViewModel
        {
            FullName = "  Nena Santos  ",
            Email = email,
            Password = "secret123",
            ConfirmPassword = "secret123",
            StallName = "Kusina ni Aling Nena",
            StallNumber = stallNumber,
            Category = "Meals",
            Description = "Lutong bahay"
        };
    }

    [Test]
    public async Task Apply_ValidForm_CreatesAccountAndPendingApplication()
    {
        var result = await _controller.Apply(ValidForm());

        var application = _context.VendorApplications.Single();
        var user = await _userManager.FindByEmailAsync("nena@gmail.com");
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(user, Is.Not.Null);
            Assert.That(user!.FullName, Is.EqualTo("Nena Santos"));
            Assert.That(application.UserId, Is.EqualTo(user.Id));
            Assert.That(application.Status, Is.EqualTo(VendorApplicationStatus.PendingApproval));
            Assert.That(_controller.TempData["SuccessMessage"], Is.Not.Null);
        });
    }

    [Test]
    public async Task Apply_CategoryNotInList_IsRejected()
    {
        var form = ValidForm();
        form.Category = "Electronics";

        var result = await _controller.Apply(form);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(_controller.ModelState.ContainsKey("Category"), Is.True);
            Assert.That(_context.VendorApplications.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task Apply_EmailAlreadyUsed_IsRejected()
    {
        await _controller.Apply(ValidForm(stallNumber: "12"));

        var result = await _controller.Apply(ValidForm(stallNumber: "13"));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(_controller.ModelState.ContainsKey("Email"), Is.True);
            Assert.That(_context.VendorApplications.Count(), Is.EqualTo(1));
        });
    }

    [TestCase(VendorApplicationStatus.PendingApproval)]
    [TestCase(VendorApplicationStatus.Approved)]
    public async Task Apply_StallNumberTaken_IsRejected(VendorApplicationStatus existingStatus)
    {
        TestDb.AddApplication(_context, TestDb.AddUser(_context, "Ana Reyes"), "12", existingStatus);

        var result = await _controller.Apply(ValidForm(stallNumber: "12"));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(_controller.ModelState.ContainsKey("StallNumber"), Is.True);
        });
    }

    [Test]
    public async Task Apply_StallNumberOnlyRejectedBefore_IsAllowed()
    {
        TestDb.AddApplication(_context, TestDb.AddUser(_context, "Ana Reyes"), "12", VendorApplicationStatus.Rejected);

        var result = await _controller.Apply(ValidForm(stallNumber: "12"));

        Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
    }

    [Test]
    public void Submitted_WithoutSuccessMessage_RedirectsToApply()
    {
        var result = _controller.Submitted() as RedirectToActionResult;

        Assert.That(result!.ActionName, Is.EqualTo("Apply"));
    }
}
