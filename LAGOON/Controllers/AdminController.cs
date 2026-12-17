using LAGOON.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Controllers
{
    [Authorize(Policy = AppConstants.AdminPolicy)]
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
