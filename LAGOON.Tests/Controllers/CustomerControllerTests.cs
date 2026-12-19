using LAGOON.Constants;
using LAGOON.Controllers;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LAGOON.Tests.Controllers;

[TestFixture]
public class CustomerControllerTests
{
    private ApplicationDbContext _context = null!;
    private ApplicationUser _customer = null!;
    private ApplicationUser _vendor = null!;
    private Stall _stall = null!;

    [SetUp]
    public void SetUp()
    {
        _context = TestDb.CreateContext();
        _customer = TestDb.AddUser(_context, "Juan Dela Cruz", AppConstants.StudentStaffRole);
        _vendor = TestDb.AddUser(_context, "Nena Santos", AppConstants.VendorRole);
        _stall = TestDb.AddStall(_context, _vendor, "Kusina ni Aling Nena");
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    private CustomerController ControllerFor(ApplicationUser user)
    {
        return TestDb.SignIn(new CustomerController(_context), user, AppConstants.StudentStaffRole);
    }

    private static PreOrderViewModel Submission(Stall stall, params (MenuItem Item, int Quantity)[] picks)
    {
        return new PreOrderViewModel
        {
            StallId = stall.Id,
            Items = picks.Select(p => new PreOrderItemInput { MenuItemId = p.Item.Id, Quantity = p.Quantity }).ToList()
        };
    }

    private static List<string> Errors(Controller controller)
    {
        return controller.ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
    }

    [Test]
    public async Task Stalls_ListsAllStallsByName()
    {
        TestDb.AddStall(_context, TestDb.AddUser(_context, "Ana Reyes"), "Bida Bites");

        var result = await ControllerFor(_customer).Stalls() as ViewResult;

        var stalls = (List<Stall>)result!.Model!;
        Assert.That(stalls.Select(s => s.Name), Is.EqualTo(new[] { "Bida Bites", "Kusina ni Aling Nena" }));
    }

    [Test]
    public async Task Menu_UnknownStall_ReturnsNotFound()
    {
        var result = await ControllerFor(_customer).Menu(999);

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task Menu_ShowsOnlyThatStallsItems()
    {
        TestDb.AddMenuItem(_context, _stall, "Adobo");
        var other = TestDb.AddStall(_context, TestDb.AddUser(_context, "Ana Reyes"), "Bida Bites");
        TestDb.AddMenuItem(_context, other, "Fishball");

        var result = await ControllerFor(_customer).Menu(_stall.Id) as ViewResult;

        var items = (List<MenuItem>)result!.Model!;
        Assert.That(items.Select(i => i.Name), Is.EqualTo(new[] { "Adobo" }));
    }

    [Test]
    public async Task PreOrder_ValidSubmission_SavesPendingOrderWithTotal()
    {
        var adobo = TestDb.AddMenuItem(_context, _stall, "Adobo", 60);
        var rice = TestDb.AddMenuItem(_context, _stall, "Rice", 15);

        var result = await ControllerFor(_customer).PreOrder(Submission(_stall, (adobo, 2), (rice, 3)));

        var order = await _context.Orders.Include(o => o.OrderItems).SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo(nameof(CustomerController.OrderConfirmation)));
            Assert.That(order.Status, Is.EqualTo(AppConstants.OrderStatus.Pending));
            Assert.That(order.CustomerId, Is.EqualTo(_customer.Id));
            Assert.That(order.TotalAmount, Is.EqualTo(165m));
            Assert.That(order.OrderItems, Has.Count.EqualTo(2));
            Assert.That(order.ReferenceNumber, Does.Match(@"^LGN-\d{8}-\d{4}$"));
        });
    }

    [Test]
    public async Task PreOrder_ZeroQuantityItemsAreLeftOut()
    {
        var adobo = TestDb.AddMenuItem(_context, _stall, "Adobo", 60);
        var rice = TestDb.AddMenuItem(_context, _stall, "Rice", 15);

        await ControllerFor(_customer).PreOrder(Submission(_stall, (adobo, 1), (rice, 0)));

        var order = await _context.Orders.Include(o => o.OrderItems).SingleAsync();
        Assert.That(order.OrderItems.Select(i => i.ProductName), Is.EqualTo(new[] { "Adobo" }));
    }

    [Test]
    public async Task PreOrder_UsesMenuPriceNotSubmittedPrice()
    {
        var adobo = TestDb.AddMenuItem(_context, _stall, "Adobo", 60);
        var submission = Submission(_stall, (adobo, 1));
        submission.Items[0].UnitPrice = 1;

        await ControllerFor(_customer).PreOrder(submission);

        var order = await _context.Orders.SingleAsync();
        Assert.That(order.TotalAmount, Is.EqualTo(60m));
    }

    [Test]
    public async Task PreOrder_ClosedStall_IsRejected()
    {
        _stall.IsOpen = false;
        await _context.SaveChangesAsync();
        var adobo = TestDb.AddMenuItem(_context, _stall, "Adobo");
        var controller = ControllerFor(_customer);

        var result = await controller.PreOrder(Submission(_stall, (adobo, 1)));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(Errors(controller), Has.Some.Contains("currently closed"));
            Assert.That(_context.Orders.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task PreOrder_SoldOutItem_IsRejected()
    {
        var adobo = TestDb.AddMenuItem(_context, _stall, "Adobo", available: false);
        var controller = ControllerFor(_customer);

        await controller.PreOrder(Submission(_stall, (adobo, 1)));

        Assert.Multiple(() =>
        {
            Assert.That(Errors(controller), Has.Some.Contains("sold out"));
            Assert.That(_context.Orders.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task PreOrder_ItemFromAnotherStall_IsRejected()
    {
        var other = TestDb.AddStall(_context, TestDb.AddUser(_context, "Ana Reyes"), "Bida Bites");
        var fishball = TestDb.AddMenuItem(_context, other, "Fishball");
        var controller = ControllerFor(_customer);

        await controller.PreOrder(Submission(_stall, (fishball, 1)));

        Assert.Multiple(() =>
        {
            Assert.That(Errors(controller), Has.Some.Contains("do not belong to this stall"));
            Assert.That(_context.Orders.Count(), Is.Zero);
        });
    }

    [TestCase(0)]
    [TestCase(51)]
    [TestCase(-1)]
    public async Task PreOrder_BadQuantity_IsRejected(int quantity)
    {
        var adobo = TestDb.AddMenuItem(_context, _stall, "Adobo");
        var controller = ControllerFor(_customer);

        var result = await controller.PreOrder(Submission(_stall, (adobo, quantity)));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(controller.ModelState.IsValid, Is.False);
            Assert.That(_context.Orders.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task PreOrder_NoItems_IsRejected()
    {
        var controller = ControllerFor(_customer);

        await controller.PreOrder(new PreOrderViewModel { StallId = _stall.Id });

        Assert.That(Errors(controller), Has.Some.Contains("at least one"));
    }

    [Test]
    public async Task PreOrder_UnknownStall_ReturnsNotFound()
    {
        var result = await ControllerFor(_customer).PreOrder(new PreOrderViewModel { StallId = 999 });

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task OrderConfirmation_OwnOrder_IsShown()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);

        var result = await ControllerFor(_customer).OrderConfirmation(order.ReferenceNumber) as ViewResult;

        Assert.That(((Order)result!.Model!).Id, Is.EqualTo(order.Id));
    }

    [Test]
    public async Task OrderConfirmation_SomeoneElsesOrder_ReturnsNotFound()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);
        var stranger = TestDb.AddUser(_context, "Pedro Penduko", AppConstants.StudentStaffRole);

        var result = await ControllerFor(stranger).OrderConfirmation(order.ReferenceNumber);

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task OrderDetails_SomeoneElsesOrder_ReturnsNotFound()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);
        var stranger = TestDb.AddUser(_context, "Pedro Penduko", AppConstants.StudentStaffRole);

        var result = await ControllerFor(stranger).OrderDetails(order.ReferenceNumber);

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task Orders_SplitsActiveAndPastOrders()
    {
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Preparing);
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Ready);
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Completed);
        TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Cancelled);
        TestDb.AddOrder(_context, TestDb.AddUser(_context, "Pedro Penduko"), _stall, AppConstants.OrderStatus.Pending);

        var result = await ControllerFor(_customer).Orders() as ViewResult;

        var model = (CustomerOrderHistoryViewModel)result!.Model!;
        Assert.Multiple(() =>
        {
            Assert.That(model.ActiveOrders, Has.Count.EqualTo(3));
            Assert.That(model.PastOrders, Has.Count.EqualTo(2));
        });
    }

    [Test]
    public async Task Orders_NewestFirst()
    {
        var older = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending, createdAt: DateTime.UtcNow.AddHours(-2));
        var newer = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending, createdAt: DateTime.UtcNow);

        var result = await ControllerFor(_customer).Orders() as ViewResult;

        var model = (CustomerOrderHistoryViewModel)result!.Model!;
        Assert.That(model.ActiveOrders.Select(o => o.Id), Is.EqualTo(new[] { newer.Id, older.Id }));
    }

    [TestCase(AppConstants.OrderStatus.Pending, false)]
    [TestCase(AppConstants.OrderStatus.Preparing, false)]
    [TestCase(AppConstants.OrderStatus.Ready, false)]
    [TestCase(AppConstants.OrderStatus.Completed, true)]
    [TestCase(AppConstants.OrderStatus.Rejected, true)]
    [TestCase(AppConstants.OrderStatus.Cancelled, true)]
    public async Task OrderStatus_ReportsStatusAndWhetherFinished(string status, bool isTerminal)
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, status);

        var result = await ControllerFor(_customer).OrderStatus(order.ReferenceNumber) as JsonResult;

        var json = TestDb.ToJson(result!.Value);
        Assert.Multiple(() =>
        {
            Assert.That(json.GetProperty("status").GetString(), Is.EqualTo(status));
            Assert.That(json.GetProperty("isTerminal").GetBoolean(), Is.EqualTo(isTerminal));
        });
    }

    [Test]
    public async Task OrderStatus_NoReference_ReturnsBadRequest()
    {
        var result = await ControllerFor(_customer).OrderStatus("");

        Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
    }

    [Test]
    public async Task OrderStatus_SomeoneElsesOrder_ReturnsNotFound()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);
        var stranger = TestDb.AddUser(_context, "Pedro Penduko", AppConstants.StudentStaffRole);

        var result = await ControllerFor(stranger).OrderStatus(order.ReferenceNumber);

        Assert.That(result, Is.InstanceOf<NotFoundResult>());
    }

    [Test]
    public async Task CancelOrder_PendingOrder_IsCancelled()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);
        var controller = ControllerFor(_customer);

        await controller.CancelOrder(order.ReferenceNumber);

        Assert.Multiple(() =>
        {
            Assert.That(_context.Orders.Single().Status, Is.EqualTo(AppConstants.OrderStatus.Cancelled));
            Assert.That(controller.TempData["SuccessMessage"], Is.Not.Null);
        });
    }

    [TestCase(AppConstants.OrderStatus.Preparing)]
    [TestCase(AppConstants.OrderStatus.Ready)]
    [TestCase(AppConstants.OrderStatus.Completed)]
    public async Task CancelOrder_AlreadyBeingHandled_IsNotCancelled(string status)
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, status);
        var controller = ControllerFor(_customer);

        await controller.CancelOrder(order.ReferenceNumber);

        Assert.Multiple(() =>
        {
            Assert.That(_context.Orders.Single().Status, Is.EqualTo(status));
            Assert.That(controller.TempData["ErrorMessage"], Is.Not.Null);
        });
    }

    [Test]
    public async Task CancelOrder_SomeoneElsesOrder_ReturnsNotFound()
    {
        var order = TestDb.AddOrder(_context, _customer, _stall, AppConstants.OrderStatus.Pending);
        var stranger = TestDb.AddUser(_context, "Pedro Penduko", AppConstants.StudentStaffRole);

        var result = await ControllerFor(stranger).CancelOrder(order.ReferenceNumber);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
            Assert.That(_context.Orders.Single().Status, Is.EqualTo(AppConstants.OrderStatus.Pending));
        });
    }
}
