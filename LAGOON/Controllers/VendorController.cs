using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LAGOON.Controllers
{
    [Authorize(Policy = AppConstants.ApprovedVendorPolicy)]
    public class VendorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly OrderStatusService _orderStatusService;

        public VendorController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            OrderStatusService orderStatusService)
        {
            _context = context;
            _userManager = userManager;
            _orderStatusService = orderStatusService;
        }

        private async Task<Stall?> GetVendorStallAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            var stall = await _context.Stalls.FirstOrDefaultAsync(s => s.OwnerUserId == userId);
            if (stall != null)
            {
                return stall;
            }

            var application = await _context.VendorApplications
                .FirstOrDefaultAsync(a => a.UserId == userId && a.Status == VendorApplicationStatus.Approved);

            if (application == null)
            {
                return null;
            }

            stall = new Stall
            {
                OwnerUserId = userId,
                Name = application.StallName,
                IsOpen = false
            };

            _context.Stalls.Add(stall);
            await _context.SaveChangesAsync();
            return stall;
        }

        private static string FormatPhilippineTime(DateTime utc)
        {
            return utc.AddHours(AppConstants.PhilippineUtcOffsetHours).ToString("hh:mm tt");
        }

        public async Task<IActionResult> Index()
        {
            var stall = await GetVendorStallAsync();
            if (stall == null) return View("UnauthorizedAccess");

            var incomingOrders = await _context.Orders
                .Include(o => o.OrderItems)
                .Include(o => o.Customer)
                .Where(o => o.StallId == stall.Id
                    && o.Status != AppConstants.OrderStatus.Completed
                    && o.Status != AppConstants.OrderStatus.Rejected
                    && o.Status != AppConstants.OrderStatus.Cancelled)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            ViewData["Title"] = "Vendor Dashboard";
            ViewData["StallName"] = stall.Name;
            ViewData["StallId"] = stall.Id;
            ViewData["IsStallOpen"] = stall.IsOpen;
            ViewData["PollingIntervalMs"] = AppConstants.OrderPollingIntervalMs;
            ViewData["TotalMenuItems"] = await _context.MenuItems.CountAsync(m => m.StallId == stall.Id);
            ViewData["SoldOutMenuItems"] = await _context.MenuItems.CountAsync(m => m.StallId == stall.Id && !m.IsAvailable);

            return View(incomingOrders);
        }

        [HttpGet]
        public async Task<IActionResult> GetIncomingOrders(int? stallId)
        {
            var stall = await GetVendorStallAsync();
            if (stall == null)
            {
                return Forbid();
            }

            if (stallId.HasValue && stallId.Value != stall.Id)
            {
                return Forbid();
            }

            var rawOrders = await _context.Orders
                .Include(o => o.OrderItems)
                .Include(o => o.Customer)
                .Where(o => o.StallId == stall.Id
                    && o.Status != AppConstants.OrderStatus.Completed
                    && o.Status != AppConstants.OrderStatus.Rejected
                    && o.Status != AppConstants.OrderStatus.Cancelled)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            var nowUtc = DateTime.UtcNow;

            var orders = rawOrders.Select(o =>
            {
                bool isNoShowEligible = _orderStatusService.IsEligibleForNoShow(o, nowUtc);
                int minutesRemaining = 0;

                if (o.Status == AppConstants.OrderStatus.Ready && o.ReadyAt.HasValue && !isNoShowEligible)
                {
                    minutesRemaining = (int)Math.Ceiling(AppConstants.NoShowWaitingMinutes - (nowUtc - o.ReadyAt.Value).TotalMinutes);
                }

                return new
                {
                    id = o.Id,
                    referenceNumber = o.ReferenceNumber,
                    customerName = !string.IsNullOrWhiteSpace(o.Customer?.FullName) ? o.Customer.FullName : o.CustomerName,
                    customerNotes = o.CustomerNotes ?? "",
                    totalAmount = o.TotalAmount,
                    status = o.Status,
                    createdAt = FormatPhilippineTime(o.CreatedAt),
                    readyAt = o.ReadyAt.HasValue ? FormatPhilippineTime(o.ReadyAt.Value) : "",
                    isNoShowEligible,
                    minutesUntilNoShow = minutesRemaining,
                    items = o.OrderItems.Select(i => new
                    {
                        productName = i.ProductName,
                        quantity = i.Quantity,
                        unitPrice = i.UnitPrice,
                        subtotal = i.Quantity * i.UnitPrice
                    })
                };
            }).ToList();

            return Json(new
            {
                stallId = stall.Id,
                count = orders.Count,
                orders
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, string targetStatus, string? reason = null)
        {
            var stall = await GetVendorStallAsync();
            if (stall == null)
            {
                return Forbid();
            }

            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId);
            if (order == null)
            {
                return NotFound(new { success = false, message = "Order not found." });
            }

            if (order.StallId != stall.Id)
            {
                return Forbid();
            }

            var (isValid, message) = _orderStatusService.TryTransition(order, targetStatus, reason);
            if (!isValid)
            {
                return BadRequest(new { success = false, message });
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message,
                newStatus = order.Status,
                readyAt = order.ReadyAt.HasValue ? FormatPhilippineTime(order.ReadyAt.Value) : "",
                cancellationReason = order.CancellationReason ?? ""
            });
        }

        [HttpGet]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var stall = await GetVendorStallAsync();
            if (stall == null)
            {
                return Forbid();
            }

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .Include(o => o.Customer)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.StallId != stall.Id)
            {
                return Forbid();
            }

            return Json(new
            {
                order.Id,
                order.ReferenceNumber,
                CustomerName = !string.IsNullOrWhiteSpace(order.Customer?.FullName) ? order.Customer.FullName : order.CustomerName,
                order.CustomerNotes,
                order.TotalAmount,
                order.Status,
                order.ReadyAt,
                order.CancellationReason,
                Items = order.OrderItems.Select(i => new { i.ProductName, i.Quantity, i.UnitPrice })
            });
        }

        public async Task<IActionResult> Menu()
        {
            var stall = await GetVendorStallAsync();
            if (stall == null) return View("UnauthorizedAccess");

            var items = await _context.MenuItems
                .Where(m => m.StallId == stall.Id)
                .OrderBy(m => m.Name)
                .ToListAsync();

            ViewData["Title"] = "Menu Management";
            ViewData["StallName"] = stall.Name;
            ViewData["IsStallOpen"] = stall.IsOpen;
            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMenuItem(string name, string? description, decimal price, bool isAvailable = true)
        {
            var stall = await GetVendorStallAsync();
            if (stall == null) return Forbid();

            if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
            {
                return BadRequest(new { success = false, message = "Item name is required (max 100 characters)." });
            }

            if (description != null && description.Length > 250)
            {
                return BadRequest(new { success = false, message = "Description cannot exceed 250 characters." });
            }

            if (price <= 0)
            {
                return BadRequest(new { success = false, message = "Price must be greater than 0." });
            }

            var item = new MenuItem
            {
                StallId = stall.Id,
                Name = name.Trim(),
                Description = description?.Trim(),
                Price = price,
                IsAvailable = isAvailable,
                CreatedAt = DateTime.UtcNow
            };

            _context.MenuItems.Add(item);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = $"'{item.Name}' has been added to your menu.",
                item = new
                {
                    item.Id,
                    item.Name,
                    item.Description,
                    item.Price,
                    item.IsAvailable
                }
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateMenuItem(int id, string name, string? description, decimal price, bool isAvailable)
        {
            var stall = await GetVendorStallAsync();
            if (stall == null) return Forbid();

            var item = await _context.MenuItems.FirstOrDefaultAsync(m => m.Id == id);
            if (item == null) return NotFound(new { success = false, message = "Menu item not found." });
            if (item.StallId != stall.Id) return Forbid();

            if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
            {
                return BadRequest(new { success = false, message = "Item name is required (max 100 characters)." });
            }

            if (description != null && description.Length > 250)
            {
                return BadRequest(new { success = false, message = "Description cannot exceed 250 characters." });
            }

            if (price <= 0)
            {
                return BadRequest(new { success = false, message = "Price must be greater than 0." });
            }

            item.Name = name.Trim();
            item.Description = description?.Trim();
            item.Price = price;
            item.IsAvailable = isAvailable;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = $"'{item.Name}' updated successfully."
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleMenuItemAvailability(int id)
        {
            var stall = await GetVendorStallAsync();
            if (stall == null) return Forbid();

            var item = await _context.MenuItems.FirstOrDefaultAsync(m => m.Id == id);
            if (item == null) return NotFound(new { success = false, message = "Menu item not found." });
            if (item.StallId != stall.Id) return Forbid();

            item.IsAvailable = !item.IsAvailable;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            string stateText = item.IsAvailable ? "Available" : "Sold Out";
            return Ok(new
            {
                success = true,
                isAvailable = item.IsAvailable,
                message = $"'{item.Name}' is now marked as {stateText}."
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMenuItem(int id)
        {
            var stall = await GetVendorStallAsync();
            if (stall == null) return Forbid();

            var item = await _context.MenuItems.FirstOrDefaultAsync(m => m.Id == id);
            if (item == null) return NotFound(new { success = false, message = "Menu item not found." });
            if (item.StallId != stall.Id) return Forbid();

            _context.MenuItems.Remove(item);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = $"'{item.Name}' has been deleted."
            });
        }

        public async Task<IActionResult> Availability()
        {
            var stall = await GetVendorStallAsync();
            if (stall == null) return View("UnauthorizedAccess");

            ViewData["Title"] = "Stall Availability";
            ViewData["StallName"] = stall.Name;
            ViewData["IsStallOpen"] = stall.IsOpen;
            return View(stall);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStallAvailability(int stallId, bool isOpen)
        {
            var stall = await GetVendorStallAsync();
            if (stall == null) return Forbid();

            if (stall.Id != stallId)
            {
                return Forbid();
            }

            stall.IsOpen = isOpen;
            await _context.SaveChangesAsync();

            string stateText = stall.IsOpen ? "OPEN and accepting pre-orders" : "CLOSED and no longer accepting pre-orders";
            return Ok(new
            {
                success = true,
                isOpen = stall.IsOpen,
                message = $"{stall.Name} is now {stateText}."
            });
        }
    }
}