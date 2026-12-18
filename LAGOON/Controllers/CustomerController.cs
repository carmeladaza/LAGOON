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

        public IActionResult Index()
        {
            return View();
        }

        // GET: /Customer/Stalls
        public IActionResult Stalls()
        {
            // TODO: Fetch registered & approved stalls from _context once Stall entity is merged
            return View();
        }

        // GET: /Customer/Map
        [HttpGet]
        public IActionResult Map()
        {
            return View();
        }

        // GET: /Customer/Menu/1
        public IActionResult Menu(int id = 1)
        {
            // TODO: Fetch stall details and menu items by stall id from _context once MenuItem entity is merged
            ViewBag.StallId = id;
            ViewBag.IsStallOpen = (id != 3); // Stall #3 simulates a Closed stall
            return View();
        }

        // GET: /Customer/PreOrder/1
        [HttpGet]
        public IActionResult PreOrder(int id = 1)
        {
            var model = BuildPreOrderViewModel(id);
            return View(model);
        }

        // POST: /Customer/PreOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PreOrder(PreOrderViewModel submission)
        {
            // Re-fetch authoritative stall & product data from server (never trust client-posted prices/availability)
            var catalog = BuildPreOrderViewModel(submission.StallId);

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

                // Preserve user input in catalog for re-rendering if validation fails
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
                            UnitPrice = catalogItem.UnitPrice, // Snapshot authoritative unit price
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

            // 3. Resolve Customer ID & FullName & Generate Unique Reference Number in DB
            var customerId = GetCurrentCustomerId();
            var customerName = await GetCurrentCustomerNameAsync();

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
                Status = "Pending",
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
                "Pending",
                "Preparing",
                "Ready for Pickup"
            };

            var viewModel = new CustomerOrderHistoryViewModel
            {
                CustomerName = await GetCurrentCustomerNameAsync(),
                ActiveOrders = customerOrders.Where(o => activeStatuses.Contains(o.Status)).ToList(),
                PastOrders = customerOrders.Where(o => !activeStatuses.Contains(o.Status)).ToList()
            };

            return View(viewModel);
        }

        // GET: /Customer/OrderDetails?referenceNumber=LGN-20261214-1234
        [HttpGet]
        public async Task<IActionResult> OrderDetails(string referenceNumber)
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

        // GET: /Customer/OrderStatus?referenceNumber=LGN-20261214-1234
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
                "Completed",
                "Rejected",
                "Cancelled"
            };

            return Json(new
            {
                status = orderStatus,
                isTerminal = terminalStatuses.Contains(orderStatus)
            });
        }

        // POST: /Customer/CancelOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(string referenceNumber)
        {
            if (string.IsNullOrWhiteSpace(referenceNumber))
            {
                return RedirectToAction(nameof(Orders));
            }

            var customerId = GetCurrentCustomerId();

            // Strict ownership check (prevents IDOR / unauthorized cancellation)
            var order = await _context.Orders
                .FirstOrDefaultAsync(o =>
                    o.ReferenceNumber == referenceNumber &&
                    o.CustomerId == customerId);

            if (order == null)
            {
                return NotFound();
            }

            // Server-side validation: allow cancellation ONLY while status is Pending
            if (!string.Equals(order.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = $"This order can no longer be cancelled because its status is already \"{order.Status}\".";
                return RedirectToAction(nameof(OrderDetails), new { referenceNumber = order.ReferenceNumber });
            }

            // TODO: Route through shared order-status transition service once merged
            order.Status = "Cancelled";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your pre-order has been cancelled.";
            return RedirectToAction(nameof(OrderDetails), new { referenceNumber = order.ReferenceNumber });
        }

        // Uses authenticated user's NameIdentifier claim (throws if missing since controller requires StudentStaffPolicy)
        private string GetCurrentCustomerId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("Authenticated user ID claim is missing.");
        }

        // Fetches the user's FullName from Identity users table so FullName is shown instead of email
        private async Task<string> GetCurrentCustomerNameAsync()
        {
            var customerId = GetCurrentCustomerId();
            return await _context.Users
                .Where(u => u.Id == customerId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? User.Identity?.Name ?? "Student/Staff Customer";
        }

        private static PreOrderViewModel BuildPreOrderViewModel(int stallId)
        {
            bool isStallOpen = (stallId != 3);

            if (stallId == 3)
            {
                return new PreOrderViewModel
                {
                    StallId = 3,
                    StallName = "Lagoon Noodle House",
                    StallSubtitle = "Stall #07 • Noodles & Dimsum",
                    IsStallOpen = false,
                    Items = new List<PreOrderItemInput>
                    {
                        new() { MenuItemId = 301, Name = "Beef Wanton Noodle Soup", Description = "Savory beef broth with handmade egg noodles.", UnitPrice = 80.00m, IsAvailable = true, Quantity = 0 },
                        new() { MenuItemId = 302, Name = "Pork Siomai (4 pcs)", Description = "Steamed pork & shrimp siomai with chili garlic.", UnitPrice = 45.00m, IsAvailable = true, Quantity = 0 }
                    }
                };
            }

            return new PreOrderViewModel
            {
                StallId = stallId,
                StallName = "Lagoon Sisig & Rice",
                StallSubtitle = "Stall #01 • Rice Meals & Silog",
                IsStallOpen = isStallOpen,
                Items = new List<PreOrderItemInput>
                {
                    new() { MenuItemId = 101, Name = "Pork Sisig with Rice", Description = "Crispy pork sisig topped with egg and calamansi.", UnitPrice = 75.00m, IsAvailable = true, Quantity = 0 },
                    new() { MenuItemId = 102, Name = "Chicken Sisig with Rice", Description = "Savory grilled chicken sisig with garlic rice.", UnitPrice = 70.00m, IsAvailable = true, Quantity = 0 },
                    new() { MenuItemId = 103, Name = "Tofu Sisig (Vegetarian)", Description = "Fried tofu cubes in special soy-mayo glaze.", UnitPrice = 65.00m, IsAvailable = false, Quantity = 0 }
                }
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