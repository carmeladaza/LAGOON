using LAGOON.Constants;
using LAGOON.Controllers;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Services;
using LAGOON.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Tests.Controllers;

[TestFixture]
public class VendorControllerTests
{
    private ApplicationDbContext _context = null!;
    private ApplicationUser _vendor = null!;
    private ApplicationUser _customer = null!;
    private Stall _stall = null!;
    private Stall _otherStall = null!;
    private VendorController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _context = TestDb.CreateContext();
        _vendor = TestDb.AddUser(_context, "Nena Santos", AppConstants.VendorRole);
        _customer = TestDb.AddUser(_context, "Juan Dela Cruz", AppConstants.StudentStaffRole);
        _stall = TestDb.AddStall(_context, _vendor, "Kusina ni Aling Nena");
        _otherStall = TestDb.AddStall(_context, TestDb.AddUser(_context, "Ana Reyes", AppConstants.VendorRole), "Bida Bites");
        _controller = ControllerFor(_vendor);
    }

    [TearDown]
    public void TearDown()
    {
        _controller.Dispose();
        _context.Dispose();
    }

    private VendorController ControllerFor(ApplicationUser user)
    {
        var controller = new VendorController(_context, TestDb.CreateUserManager(_context), new OrderStatusService());
        return TestDb.SignIn(controller, user, AppConstants.VendorRole);
    }

    [Test]
    public async Task UpdateOrderStatus_AcceptPendingOrder_MovesToPreparing()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);

        var result = await _controller.UpdateOrderStatus(order.Id, AppConstants.OrderStatus.Preparing);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            Assert.That(_context.Orders.Find(order.Id)!.Status, Is.EqualTo(AppConstants.OrderStatus.Preparing));
        });
    }

    [Test]
    public async Task UpdateOrderStatus_MarkReady_SavesReadyTime()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Preparing);

        await _controller.UpdateOrderStatus(order.Id, AppConstants.OrderStatus.Ready);

        Assert.That(_context.Orders.Find(order.Id)!.ReadyAt, Is.Not.Null);
    }

    [Test]
    public async Task UpdateOrderStatus_SkippingSteps_ReturnsBadRequest()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);

        var result = await _controller.UpdateOrderStatus(order.Id, AppConstants.OrderStatus.Completed);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
            Assert.That(_context.Orders.Find(order.Id)!.Status, Is.EqualTo(AppConstants.OrderStatus.Pending));
        });
    }

    [Test]
    public async Task UpdateOrderStatus_AnotherStallsOrder_IsForbidden()
    {
        var order = TestDb.AddOrder(_context, _customer, _otherStall, AppConstants.OrderStatus.Pending);

        var result = await _controller.UpdateOrderStatus(order.Id, AppConstants.OrderStatus.Preparing);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ForbidResult>());
            Assert.That(_context.Orders.Find(order.Id)!.Status, Is.EqualTo(AppConstants.OrderStatus.Pending));
        });
    }

    [Test]
    public async Task UpdateOrderStatus_UnknownOrder_ReturnsNotFound()
    {
        var result = await _controller.UpdateOrderStatus(999, AppConstants.OrderStatus.Preparing);

        Assert.That(result, Is.InstanceOf<NotFoundObjectResult>());
    }

    [Test]
    public async Task UpdateOrderStatus_NoShowAfterWaiting_CancelsOrder()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Ready, readyAt: DateTime.UtcNow.AddMinutes(-20));

        var result = await _controller.UpdateOrderStatus(order.Id, AppConstants.OrderStatus.Cancelled, AppConstants.CancellationReasons.NoShow);

        var saved = _context.Orders.Find(order.Id)!;
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            Assert.That(saved.Status, Is.EqualTo(AppConstants.OrderStatus.Cancelled));
            Assert.That(saved.CancellationReason, Is.EqualTo(AppConstants.CancellationReasons.NoShow));
        });
    }

    [Test]
    public async Task UpdateOrderStatus_NoShowTooEarly_ReturnsBadRequest()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Ready, readyAt: DateTime.UtcNow.AddMinutes(-3));

        var result = await _controller.UpdateOrderStatus(order.Id, AppConstants.OrderStatus.Cancelled, AppConstants.CancellationReasons.NoShow);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
            Assert.That(_context.Orders.Find(order.Id)!.Status, Is.EqualTo(AppConstants.OrderStatus.Ready));
        });
    }

    [Test]
    public async Task GetIncomingOrders_OnlyOwnStallsOpenOrders()
    {
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Ready);
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Completed);
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Rejected);
        TestDb.AddOrder(_context, _customer, _otherStall, AppConstants.OrderStatus.Pending);

        var result = await _controller.GetIncomingOrders(null) as JsonResult;

        var json = TestDb.ToJson(result!.Value);
        Assert.That(json.GetProperty("count").GetInt32(), Is.EqualTo(2));
    }

    [Test]
    public async Task GetIncomingOrders_AnotherStallsId_IsForbidden()
    {
        var result = await _controller.GetIncomingOrders(_otherStall.Id);

        Assert.That(result, Is.InstanceOf<ForbidResult>());
    }

    [Test]
    public async Task GetIncomingOrders_ShowsNoShowCountdown()
    {
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Ready, readyAt: DateTime.UtcNow.AddMinutes(-5));

        var result = await _controller.GetIncomingOrders(null) as JsonResult;

        var order = TestDb.ToJson(result!.Value).GetProperty("orders")[0];
        Assert.Multiple(() =>
        {
            Assert.That(order.GetProperty("isNoShowEligible").GetBoolean(), Is.False);
            Assert.That(order.GetProperty("minutesUntilNoShow").GetInt32(), Is.EqualTo(10));
        });
    }

    [Test]
    public async Task CreateMenuItem_Valid_SavesTrimmedItem()
    {
        var result = await _controller.CreateMenuItem("  Sinigang  ", "  Maasim  ", 75);

        var item = _context.MenuItems.Single();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            Assert.That(item.Name, Is.EqualTo("Sinigang"));
            Assert.That(item.Description, Is.EqualTo("Maasim"));
            Assert.That(item.StallId, Is.EqualTo(_stall.Id));
        });
    }

    [TestCase("", 50)]
    [TestCase("   ", 50)]
    [TestCase("Sinigang", 0)]
    [TestCase("Sinigang", -10)]
    public async Task CreateMenuItem_BadNameOrPrice_ReturnsBadRequest(string name, decimal price)
    {
        var result = await _controller.CreateMenuItem(name, null, price);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
            Assert.That(_context.MenuItems.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task CreateMenuItem_NameTooLong_ReturnsBadRequest()
    {
        var result = await _controller.CreateMenuItem(new string('a', 101), null, 50);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }

    [Test]
    public async Task CreateMenuItem_DescriptionTooLong_ReturnsBadRequest()
    {
        var result = await _controller.CreateMenuItem("Sinigang", new string('a', 251), 50);

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }

    [Test]
    public async Task UpdateMenuItem_OwnItem_IsUpdated()
    {
        var item = TestDb.AddMenuItem(_context, _stall, "Adobo", 60);

        await _controller.UpdateMenuItem(item.Id, "Adobong Manok", "Masarap", 70, false);

        var saved = _context.MenuItems.Find(item.Id)!;
        Assert.Multiple(() =>
        {
            Assert.That(saved.Name, Is.EqualTo("Adobong Manok"));
            Assert.That(saved.Price, Is.EqualTo(70m));
            Assert.That(saved.IsAvailable, Is.False);
            Assert.That(saved.UpdatedAt, Is.Not.Null);
        });
    }

    [Test]
    public async Task UpdateMenuItem_AnotherStallsItem_IsForbidden()
    {
        var item = TestDb.AddMenuItem(_context, _otherStall, "Fishball", 20);

        var result = await _controller.UpdateMenuItem(item.Id, "Kwek-kwek", null, 25, true);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ForbidResult>());
            Assert.That(_context.MenuItems.Find(item.Id)!.Name, Is.EqualTo("Fishball"));
        });
    }

    [Test]
    public async Task ToggleMenuItemAvailability_FlipsSoldOut()
    {
        var item = TestDb.AddMenuItem(_context, _stall, "Adobo");

        await _controller.ToggleMenuItemAvailability(item.Id);

        Assert.That(_context.MenuItems.Find(item.Id)!.IsAvailable, Is.False);
    }

    [Test]
    public async Task DeleteMenuItem_OwnItem_IsRemoved()
    {
        var item = TestDb.AddMenuItem(_context, _stall, "Adobo");

        await _controller.DeleteMenuItem(item.Id);

        Assert.That(_context.MenuItems.Count(), Is.Zero);
    }

    [Test]
    public async Task DeleteMenuItem_AnotherStallsItem_IsForbidden()
    {
        var item = TestDb.AddMenuItem(_context, _otherStall, "Fishball");

        var result = await _controller.DeleteMenuItem(item.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ForbidResult>());
            Assert.That(_context.MenuItems.Count(), Is.EqualTo(1));
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ToggleStallAvailability_OwnStall_SetsOpenState(bool isOpen)
    {
        await _controller.ToggleStallAvailability(_stall.Id, isOpen);

        Assert.That(_context.Stalls.Find(_stall.Id)!.IsOpen, Is.EqualTo(isOpen));
    }

    [Test]
    public async Task ToggleStallAvailability_AnotherStall_IsForbidden()
    {
        var result = await _controller.ToggleStallAvailability(_otherStall.Id, false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ForbidResult>());
            Assert.That(_context.Stalls.Find(_otherStall.Id)!.IsOpen, Is.True);
        });
    }

    [Test]
    public async Task Availability_ApprovedVendorWithoutStall_GetsClosedStallCreated()
    {
        var newVendor = TestDb.AddUser(_context, "Lito Lapid", AppConstants.VendorRole);
        TestDb.AddApplication(_context, newVendor, "30", VendorApplicationStatus.Approved, stallName: "Lito's Lugawan");

        var result = await ControllerFor(newVendor).Availability() as ViewResult;

        var stall = (Stall)result!.Model!;
        Assert.Multiple(() =>
        {
            Assert.That(stall.Name, Is.EqualTo("Lito's Lugawan"));
            Assert.That(stall.IsOpen, Is.False);
            Assert.That(stall.OwnerUserId, Is.EqualTo(newVendor.Id));
        });
    }

    [Test]
    public async Task Index_VendorWithoutApprovedApplication_SeesUnauthorizedPage()
    {
        var newVendor = TestDb.AddUser(_context, "Lito Lapid", AppConstants.VendorRole);
        TestDb.AddApplication(_context, newVendor, "30");

        var result = await ControllerFor(newVendor).Index() as ViewResult;

        Assert.That(result!.ViewName, Is.EqualTo("UnauthorizedAccess"));
    }
}
