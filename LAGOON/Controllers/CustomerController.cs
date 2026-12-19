using System.Security.Claims;
using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LAGOON.Controllers
{
    [Authorize(Policy = AppConstants.StudentStaffPolicy)]
    public class CustomerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CustomerController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var featuredStalls = await _context.Stalls
                .AsNoTracking()
                .OrderByDescending(s => s.IsOpen)
                .ThenBy(s => s.Name)
                .Take(3)
                .ToListAsync();

            return View(featuredStalls);
        }

        // GET: /Customer/Stalls
        public async Task<IActionResult> Stalls()
        {
            var stalls = await _context.Stalls
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(stalls);
        }

        // GET: /Customer/Map
        [HttpGet]
        public IActionResult Map()
        {
            return View();
        }

        // GET: /Customer/Menu/1
        public async Task<IActionResult> Menu(int id = 1)
        {
            var stall = await _context.Stalls
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (stall == null)
            {
                return NotFound();
            }

            var menuItems = await _context.MenuItems
                .AsNoTracking()
                .Where(m => m.StallId == id)
                .OrderBy(m => m.Name)
                .ToListAsync();

            ViewBag.StallId = stall.Id;
            ViewBag.StallName = stall.Name;
            ViewBag.IsStallOpen = stall.IsOpen;

            return View(menuItems);
        }

        // GET: /Customer/PreOrder/1
        [HttpGet]
        public async Task<IActionResult> PreOrder(int id = 1)
        {
            var model = await BuildPreOrderViewModelAsync(id);
            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        // POST: /Customer/PreOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PreOrder(PreOrderViewModel submission)
        {
            var catalog = await BuildPreOrderViewModelAsync(submission.StallId);
            if (catalog == null)
            {
                return NotFound();
            }

            // 1. Validate Stall Status
            if (!catalog.IsStallOpen)
            {
                ModelState.AddModelError(string.Empty, "This stall is currently closed. Pre-orders can only be submitted to open stalls.");
                return View(catalog);
            }

            if (submission.Items == null || submission.Items.Count == 0)
            {
                ModelState.AddModelError(string.Empty, "Please select at least one available product to pre-order.");
                return View(catalog);
            }

            var selectedOrderItems = new List<OrderItem>();

            // 2. Validate Quantities & Product Availability on Server
            foreach (var submittedItem in submission.Items)
            {
                var catalogItem = catalog.Items.FirstOrDefault(c => c.MenuItemId == submittedItem.MenuItemId);

                if (catalogItem == null)
                {
                    ModelState.AddModelError(string.Empty, "One or more selected items do not belong to this stall.");
                    return View(MergeSubmittedQuantities(catalog, submission.Items));
                }

                catalogItem.Quantity = submittedItem.Quantity;

                if (submittedItem.Quantity < 0 || submittedItem.Quantity > 50)
                {
                    ModelState.AddModelError(string.Empty, $"Invalid quantity for {catalogItem.Name}. Quantity must be between 0 and 50.");
                }

                if (submittedItem.Quantity > 0)
                {
                    if (!catalogItem.IsAvailable)
                    {
                        ModelState.AddModelError(string.Empty, $"\"{catalogItem.Name}\" is sold out and cannot be ordered.");
                    }
                    else
                    {
                        selectedOrderItems.Add(new OrderItem
                        {
                            MenuItemId = catalogItem.MenuItemId,
                            ProductName = catalogItem.Name,
                            UnitPrice = catalogItem.UnitPrice,
                            Quantity = submittedItem.Quantity
                        });
                    }
                }
            }

            if (selectedOrderItems.Count == 0 && ModelState.IsValid)
            {
                ModelState.AddModelError(string.Empty, "Please select a quantity of at least 1 for an available item.");
            }

            if (!ModelState.IsValid)
            {
                return View(catalog);
            }

            // 3. Generate Unique Reference Number & Save Order to Database
            var customerId = GetCurrentCustomerId();
            if (string.IsNullOrEmpty(customerId))
            {
                customerId = "guest-student-staff";
            }
            var customerName = User.Identity?.Name ?? "Student/Staff Customer";

            string refNumber;
            do
            {
                var datePart = DateTime.UtcNow.AddHours(8).ToString("yyyyMMdd");
                var randomPart = Random.Shared.Next(1000, 9999);
                refNumber = $"LGN-{datePart}-{randomPart}";
            }
            while (await _context.Orders.AnyAsync(o => o.ReferenceNumber == refNumber));

            var createdOrder = new Order
            {
                ReferenceNumber = refNumber,
                CustomerId = customerId,
                CustomerName = customerName,
                StallId = catalog.StallId,
                StallName = catalog.StallName,
                TotalAmount = selectedOrderItems.Sum(i => i.UnitPrice * i.Quantity),
                Status = AppConstants.OrderStatus.Pending,
                PaymentMethod = "Over-the-Counter Cash upon Pickup",
                CreatedAt = DateTime.UtcNow,
                OrderItems = selectedOrderItems
            };

            _context.Orders.Add(createdOrder);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(OrderConfirmation), new { referenceNumber = createdOrder.ReferenceNumber });
        }

        // GET: /Customer/OrderConfirmation?referenceNumber=LGN-20261214-1234
        [HttpGet]
        public async Task<IActionResult> OrderConfirmation(string referenceNumber)
        {
            if (string.IsNullOrWhiteSpace(referenceNumber))
            {
                return RedirectToAction(nameof(Orders));
            }

            var customerId = GetCurrentCustomerId();

            // Enforce strict order ownership: query requires BOTH matching ReferenceNumber AND current CustomerId
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o =>
                    o.ReferenceNumber == referenceNumber &&
                    o.CustomerId == customerId);

            // Return NotFound (404) if order does not exist OR belongs to another customer (prevents IDOR enumeration)
            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // GET: /Customer/Orders
        [HttpGet]
        public async Task<IActionResult> Orders()
        {
            var customerId = GetCurrentCustomerId();

            var customerOrders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .Where(o => o.CustomerId == customerId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            var activeStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                AppConstants.OrderStatus.Pending,
                AppConstants.OrderStatus.Preparing,
                AppConstants.OrderStatus.Ready
            };

            var viewModel = new CustomerOrderHistoryViewModel
            {
                CustomerName = await GetCurrentCustomerNameAsync(),
                ActiveOrders = customerOrders.Where(o => activeStatuses.Contains(o.Status)).ToList(),
                PastOrders = customerOrders.Where(o => !activeStatuses.Contains(o.Status)).ToList()
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> OrderDetails(string referenceNumber)
        {
            if (string.IsNullOrWhiteSpace(referenceNumber))
            {
                return RedirectToAction(nameof(Orders));
            }

            var customerId = GetCurrentCustomerId();

            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o =>
                    o.ReferenceNumber == referenceNumber &&
                    o.CustomerId == customerId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [HttpGet]
        public async Task<IActionResult> OrderStatus(string referenceNumber)
        {
            if (string.IsNullOrWhiteSpace(referenceNumber))
            {
                return BadRequest(new { message = "Reference number is required." });
            }

            var customerId = GetCurrentCustomerId();

            var orderStatus = await _context.Orders
                .AsNoTracking()
                .Where(o => o.ReferenceNumber == referenceNumber && o.CustomerId == customerId)
                .Select(o => o.Status)
                .FirstOrDefaultAsync();

            if (orderStatus == null)
            {
                return NotFound();
            }

            var terminalStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                AppConstants.OrderStatus.Completed,
                AppConstants.OrderStatus.Rejected,
                AppConstants.OrderStatus.Cancelled
            };

            return Json(new
            {
                status = orderStatus,
                isTerminal = terminalStatuses.Contains(orderStatus)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(string referenceNumber)
        {
            if (string.IsNullOrWhiteSpace(referenceNumber))
            {
                return RedirectToAction(nameof(Orders));
            }

            var customerId = GetCurrentCustomerId();

            var order = await _context.Orders
                .FirstOrDefaultAsync(o =>
                    o.ReferenceNumber == referenceNumber &&
                    o.CustomerId == customerId);

            if (order == null)
            {
                return NotFound();
            }

            if (!string.Equals(order.Status, AppConstants.OrderStatus.Pending, StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = $"This order can no longer be cancelled because its status is already \"{order.Status}\".";
                return RedirectToAction(nameof(OrderDetails), new { referenceNumber = order.ReferenceNumber });
            }

            order.Status = AppConstants.OrderStatus.Cancelled;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your pre-order has been cancelled.";
            return RedirectToAction(nameof(OrderDetails), new { referenceNumber = order.ReferenceNumber });
        }

        private string GetCurrentCustomerId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        }

        private Task<string> GetCurrentCustomerNameAsync()
        {
            var name = User.Identity?.Name ?? "Student/Staff Customer";
            return Task.FromResult(name);
        }

        private async Task<PreOrderViewModel?> BuildPreOrderViewModelAsync(int stallId)
        {
            var stall = await _context.Stalls
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == stallId);

            if (stall == null)
            {
                return null;
            }

            var menuItems = await _context.MenuItems
                .AsNoTracking()
                .Where(m => m.StallId == stallId)
                .OrderBy(m => m.Name)
                .Select(m => new PreOrderItemInput
                {
                    MenuItemId = m.Id,
                    Name = m.Name,
                    Description = m.Description,
                    UnitPrice = m.Price,
                    IsAvailable = m.IsAvailable,
                    Quantity = 0
                })
                .ToListAsync();

            return new PreOrderViewModel
            {
                StallId = stall.Id,
                StallName = stall.Name,
                StallSubtitle = $"Stall #{stall.Id:00}",
                IsStallOpen = stall.IsOpen,
                Items = menuItems
            };
        }

        private static PreOrderViewModel MergeSubmittedQuantities(PreOrderViewModel catalog, List<PreOrderItemInput> submitted)
        {
            foreach (var item in catalog.Items)
            {
                var match = submitted.FirstOrDefault(s => s.MenuItemId == item.MenuItemId);
                if (match != null)
                {
                    item.Quantity = match.Quantity;
                }
            }
            return catalog;
        }
    }
}