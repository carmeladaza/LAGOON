using LAGOON.Constants;
using LAGOON.Models;
using LAGOON.Services;

namespace LAGOON.Tests.Rules;

[TestFixture]
public class OrderStatusServiceTests
{
    private OrderStatusService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new OrderStatusService();
    }

    private static Order MakeOrder(string status, DateTime? readyAt = null)
    {
        return new Order { ReferenceNumber = "LGN-20261219-1234", Status = status, ReadyAt = readyAt };
    }

    [TestCase(AppConstants.OrderStatus.Pending, AppConstants.OrderStatus.Preparing)]
    [TestCase(AppConstants.OrderStatus.Pending, AppConstants.OrderStatus.Rejected)]
    [TestCase(AppConstants.OrderStatus.Preparing, AppConstants.OrderStatus.Ready)]
    [TestCase(AppConstants.OrderStatus.Ready, AppConstants.OrderStatus.Completed)]
    public void TryTransition_AllowedStep_ChangesStatus(string current, string target)
    {
        var order = MakeOrder(current);

        var (isValid, _) = _service.TryTransition(order, target);

        Assert.Multiple(() =>
        {
            Assert.That(isValid, Is.True);
            Assert.That(order.Status, Is.EqualTo(target));
        });
    }

    [TestCase(AppConstants.OrderStatus.Pending, AppConstants.OrderStatus.Ready)]
    [TestCase(AppConstants.OrderStatus.Pending, AppConstants.OrderStatus.Completed)]
    [TestCase(AppConstants.OrderStatus.Preparing, AppConstants.OrderStatus.Pending)]
    [TestCase(AppConstants.OrderStatus.Ready, AppConstants.OrderStatus.Preparing)]
    [TestCase(AppConstants.OrderStatus.Completed, AppConstants.OrderStatus.Pending)]
    [TestCase(AppConstants.OrderStatus.Rejected, AppConstants.OrderStatus.Preparing)]
    public void TryTransition_NotInWorkflow_IsRejectedAndStatusUnchanged(string current, string target)
    {
        var order = MakeOrder(current);

        var (isValid, message) = _service.TryTransition(order, target);

        Assert.Multiple(() =>
        {
            Assert.That(isValid, Is.False);
            Assert.That(order.Status, Is.EqualTo(current));
            Assert.That(message, Does.Contain("Invalid status transition"));
        });
    }

    [Test]
    public void TryTransition_ToReady_RecordsReadyTime()
    {
        var order = MakeOrder(AppConstants.OrderStatus.Preparing);
        var before = DateTime.UtcNow;

        _service.TryTransition(order, AppConstants.OrderStatus.Ready);

        Assert.That(order.ReadyAt, Is.Not.Null.And.GreaterThanOrEqualTo(before));
    }

    [Test]
    public void TryTransition_NullOrder_ReturnsNotFound()
    {
        var (isValid, message) = _service.TryTransition(null!, AppConstants.OrderStatus.Preparing);

        Assert.Multiple(() =>
        {
            Assert.That(isValid, Is.False);
            Assert.That(message, Is.EqualTo("Order not found."));
        });
    }

    [TestCase(AppConstants.OrderStatus.Pending)]
    [TestCase(AppConstants.OrderStatus.Preparing)]
    [TestCase(AppConstants.OrderStatus.Completed)]
    public void TryTransition_CancelWhenNotReady_IsRejected(string current)
    {
        var order = MakeOrder(current, DateTime.UtcNow.AddMinutes(-30));

        var (isValid, message) = _service.TryTransition(order, AppConstants.OrderStatus.Cancelled, AppConstants.CancellationReasons.NoShow);

        Assert.Multiple(() =>
        {
            Assert.That(isValid, Is.False);
            Assert.That(order.Status, Is.EqualTo(current));
            Assert.That(message, Does.Contain("Only Ready orders"));
        });
    }

    [Test]
    public void TryTransition_CancelReadyWithoutReadyTime_IsRejected()
    {
        var order = MakeOrder(AppConstants.OrderStatus.Ready);

        var (isValid, message) = _service.TryTransition(order, AppConstants.OrderStatus.Cancelled, AppConstants.CancellationReasons.NoShow);

        Assert.Multiple(() =>
        {
            Assert.That(isValid, Is.False);
            Assert.That(message, Does.Contain("Ready timestamp is missing"));
        });
    }

    [Test]
    public void TryTransition_CancelBeforeWaitingPeriod_IsRejected()
    {
        var order = MakeOrder(AppConstants.OrderStatus.Ready, DateTime.UtcNow.AddMinutes(-5));

        var (isValid, message) = _service.TryTransition(order, AppConstants.OrderStatus.Cancelled, AppConstants.CancellationReasons.NoShow);

        Assert.Multiple(() =>
        {
            Assert.That(isValid, Is.False);
            Assert.That(order.Status, Is.EqualTo(AppConstants.OrderStatus.Ready));
            Assert.That(message, Does.Contain("not yet eligible"));
        });
    }

    [TestCase(null)]
    [TestCase("Changed my mind")]
    public void TryTransition_CancelWithWrongReason_IsRejected(string? reason)
    {
        var order = MakeOrder(AppConstants.OrderStatus.Ready, DateTime.UtcNow.AddMinutes(-20));

        var (isValid, message) = _service.TryTransition(order, AppConstants.OrderStatus.Cancelled, reason);

        Assert.Multiple(() =>
        {
            Assert.That(isValid, Is.False);
            Assert.That(message, Does.Contain("Invalid cancellation reason"));
        });
    }

    [Test]
    public void TryTransition_NoShowAfterWaitingPeriod_CancelsOrder()
    {
        var order = MakeOrder(AppConstants.OrderStatus.Ready, DateTime.UtcNow.AddMinutes(-20));

        var (isValid, _) = _service.TryTransition(order, AppConstants.OrderStatus.Cancelled, AppConstants.CancellationReasons.NoShow);

        Assert.Multiple(() =>
        {
            Assert.That(isValid, Is.True);
            Assert.That(order.Status, Is.EqualTo(AppConstants.OrderStatus.Cancelled));
            Assert.That(order.CancellationReason, Is.EqualTo(AppConstants.CancellationReasons.NoShow));
            Assert.That(order.CancelledAt, Is.Not.Null);
        });
    }

    [TestCase(14, false)]
    [TestCase(15, true)]
    [TestCase(60, true)]
    public void IsEligibleForNoShow_DependsOnMinutesSinceReady(int minutesSinceReady, bool expected)
    {
        var now = new DateTime(2026, 12, 19, 4, 0, 0, DateTimeKind.Utc);
        var order = MakeOrder(AppConstants.OrderStatus.Ready, now.AddMinutes(-minutesSinceReady));

        bool eligible = _service.IsEligibleForNoShow(order, now);

        Assert.That(eligible, Is.EqualTo(expected));
    }

    [TestCase(AppConstants.OrderStatus.Preparing)]
    [TestCase(AppConstants.OrderStatus.Completed)]
    public void IsEligibleForNoShow_OrderNotReady_ReturnsFalse(string status)
    {
        var order = MakeOrder(status, DateTime.UtcNow.AddHours(-1));

        Assert.That(_service.IsEligibleForNoShow(order), Is.False);
    }

    [Test]
    public void IsEligibleForNoShow_NoReadyTime_ReturnsFalse()
    {
        var order = MakeOrder(AppConstants.OrderStatus.Ready);

        Assert.That(_service.IsEligibleForNoShow(order), Is.False);
    }
}
