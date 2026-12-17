using LAGOON.Constants;
using LAGOON.Models;

namespace LAGOON.Services
{
    public class OrderStatusService
    {
        public bool IsEligibleForNoShow(Order order, DateTime? nowUtc = null)
        {
            if (order == null || order.Status != AppConstants.OrderStatus.Ready || !order.ReadyAt.HasValue)
            {
                return false;
            }

            var current = nowUtc ?? DateTime.UtcNow;
            var elapsed = current - order.ReadyAt.Value;
            return elapsed.TotalMinutes >= AppConstants.NoShowWaitingMinutes;
        }

        public (bool IsValid, string Message) TryTransition(Order order, string targetStatus, string? reason = null)
        {
            if (order == null)
            {
                return (false, "Order not found.");
            }

            string current = order.Status;

            // Handle No-Show cancellation (Issue #19)
            if (targetStatus == AppConstants.OrderStatus.Cancelled)
            {
                if (current != AppConstants.OrderStatus.Ready)
                {
                    return (false, "Only Ready orders can be cancelled as No-Show.");
                }

                if (!order.ReadyAt.HasValue)
                {
                    return (false, "Cannot verify waiting period because Ready timestamp is missing.");
                }

                if (!IsEligibleForNoShow(order))
                {
                    var remaining = Math.Ceiling(AppConstants.NoShowWaitingMinutes - (DateTime.UtcNow - order.ReadyAt.Value).TotalMinutes);
                    return (false, $"Order is not yet eligible for No-Show cancellation. Please wait {remaining} more minute(s).");
                }

                if (reason != AppConstants.CancellationReasons.NoShow)
                {
                    return (false, "Invalid cancellation reason for vendor cancellation.");
                }

                order.Status = AppConstants.OrderStatus.Cancelled;
                order.CancellationReason = AppConstants.CancellationReasons.NoShow;
                order.CancelledAt = DateTime.UtcNow;

                return (true, $"Order {order.ReferenceNumber} has been cancelled due to No-Show.");
            }

            bool isAllowed = (current, targetStatus) switch
            {
                (AppConstants.OrderStatus.Pending, AppConstants.OrderStatus.Preparing) => true,
                (AppConstants.OrderStatus.Pending, AppConstants.OrderStatus.Rejected) => true,
                (AppConstants.OrderStatus.Preparing, AppConstants.OrderStatus.Ready) => true,
                (AppConstants.OrderStatus.Ready, AppConstants.OrderStatus.Completed) => true,
                _ => false
            };

            if (!isAllowed)
            {
                return (false, $"Invalid status transition from '{current}' to '{targetStatus}'.");
            }

            order.Status = targetStatus;

            if (targetStatus == AppConstants.OrderStatus.Ready)
            {
                order.ReadyAt = DateTime.UtcNow;
            }

            string feedback = targetStatus switch
            {
                AppConstants.OrderStatus.Preparing => $"Order {order.ReferenceNumber} accepted and is now Preparing.",
                AppConstants.OrderStatus.Rejected => $"Order {order.ReferenceNumber} has been Rejected.",
                AppConstants.OrderStatus.Ready => $"Order {order.ReferenceNumber} is now Ready for pickup!",
                AppConstants.OrderStatus.Completed => $"Order {order.ReferenceNumber} marked as Completed.",
                _ => $"Order {order.ReferenceNumber} updated to {targetStatus}."
            };

            return (true, feedback);
        }
    }
}