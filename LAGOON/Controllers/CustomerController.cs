using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Controllers
{
    public class CustomerController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        // GET: /Customer/Stalls
        public IActionResult Stalls()
        {
            // TODO: Fetch registered & approved stalls from _context.Stalls once Issue #2 is merged
            return View();
        }

        // GET: /Customer/Menu/1
        public IActionResult Menu(int id = 1)
        {
            // TODO: Fetch stall details and menu items by stall id from _context once Issues #2 & #18 are merged
            ViewBag.StallId = id;
            ViewBag.IsStallOpen = (id != 3); // Stall #3 simulates a Closed stall
            return View();
        }
    }
}