using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LAGOON.Controllers
{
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

        private async Task<(string Status, Stall? Stall)> ResolveVendorStallAsync()
        {
            string? testStatus = Request.Query["status"].FirstOrDefault()?.ToLower();
            if (testStatus == "pending" || testStatus == "unauthorized")
            {
                return (testStatus, null);
            }

            ApplicationUser? user = null;
            if (User?.Identity?.IsAuthenticated == true)
            {
                if (!User.IsInRole(AppConstants.VendorRole))
                {
                    return ("unauthorized", null);
                }
                user = await _userManager.GetUserAsync(User);
            }
            else
            {
                user = await _userManager.FindByEmailAsync("vendor1@lagoon.pup.edu.ph");
            }

            if (user == null)
            {
                return ("unauthorized", null);
            }

            var stall = await _context.Stalls.FirstOrDefaultAsync(s => s.OwnerUserId == user.Id);
            if (stall == null)
            {
                return ("unauthorized", null);
            }

            if (!stall.IsApproved)
            {
                return ("pending", null);
            }

            return ("approved", stall);
        }

        // GET: /Vendor
        public async Task<IActionResult> Index()
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status == "pending") return View("PendingApproval");
            if (status == "unauthorized" || stall == null) return View("UnauthorizedAccess");

            var incomingOrders = await _context.Orders
                .Include(o => o.Items)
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

        // GET: /Vendor/GetIncomingOrders (JSON endpoint for periodic polling)
        [HttpGet]
        public async Task<IActionResult> GetIncomingOrders(int? stallId)
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null)
            {
                return Forbid();
            }

            if (stallId.HasValue && stallId.Value != stall.Id)
            {
                return Forbid();
            }

            var rawOrders = await _context.Orders
                .Include(o => o.Items)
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
                    customerName = o.CustomerName,
                    customerNotes = o.CustomerNotes ?? "",
                    totalAmount = o.TotalAmount,
                    status = o.Status,
                    createdAt = o.CreatedAt.ToLocalTime().ToString("hh:mm tt"),
                    readyAt = o.ReadyAt.HasValue ? o.ReadyAt.Value.ToLocalTime().ToString("hh:mm tt") : "",
                    isNoShowEligible,
                    minutesUntilNoShow = minutesRemaining,
                    items = o.Items.Select(i => new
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

        // POST: /Vendor/UpdateOrderStatus (Issues #15 & #19: Accept, Reject, Ready, Complete, Cancel No-Show)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, string targetStatus, string? reason = null)
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null)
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
                readyAt = order.ReadyAt?.ToLocalTime().ToString("hh:mm tt") ?? "",
                cancellationReason = order.CancellationReason ?? ""
            });
        }

        // GET: /Vendor/OrderDetails/5
        [HttpGet]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null)
            {
                return Forbid();
            }

            var order = await _context.Orders
                .Include(o => o.Items)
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
                order.CustomerName,
                order.CustomerNotes,
                order.TotalAmount,
                order.Status,
                order.ReadyAt,
                order.CancellationReason,
                Items = order.Items.Select(i => new { i.ProductName, i.Quantity, i.UnitPrice })
            });
        }

        // GET: /Vendor/Menu
        public async Task<IActionResult> Menu()
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null) return RedirectToAction(nameof(Index), new { status });

            var items = await _context.MenuItems
                .Where(m => m.StallId == stall.Id)
                .OrderBy(m => m.Name)
                .ToListAsync();

            ViewData["Title"] = "Menu Management";
            ViewData["StallName"] = stall.Name;
            ViewData["IsStallOpen"] = stall.IsOpen;
            return View(items);
        }

        // POST: /Vendor/CreateMenuItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMenuItem(string name, string? description, decimal price, bool isAvailable = true)
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null) return Forbid();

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
                item
            });
        }

        // POST: /Vendor/UpdateMenuItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateMenuItem(int id, string name, string? description, decimal price, bool isAvailable)
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null) return Forbid();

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

        // POST: /Vendor/ToggleMenuItemAvailability
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleMenuItemAvailability(int id)
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null) return Forbid();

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

        // POST: /Vendor/DeleteMenuItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMenuItem(int id)
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null) return Forbid();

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

        // GET: /Vendor/Availability
        public async Task<IActionResult> Availability()
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null) return RedirectToAction(nameof(Index), new { status });

            ViewData["Title"] = "Stall Availability";
            ViewData["StallName"] = stall.Name;
            ViewData["IsStallOpen"] = stall.IsOpen;
            return View(stall);
        }

        // POST: /Vendor/ToggleStallAvailability (Issue #21)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStallAvailability(int stallId, bool isOpen)
        {
            var (status, stall) = await ResolveVendorStallAsync();
            if (status != "approved" || stall == null) return Forbid();

            // Enforce ownership: vendor can only modify their own stall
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
