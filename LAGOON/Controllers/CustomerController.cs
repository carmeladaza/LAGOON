using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Controllers
{
    // TODO: Uncomment once Issue 7 (Authentication/Roles) is merged para raw gagana
    // [Authorize(Roles = "Student,Staff")]
    public class CustomerController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
