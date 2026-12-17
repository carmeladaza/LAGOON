using LAGOON.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Controllers
{
    [Authorize(Policy = AppConstants.ApprovedVendorPolicy)]
    public class VendorController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
