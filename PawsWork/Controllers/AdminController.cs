using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PawsWork.Controllers
{
    [Authorize(Roles = "admin")]
    public class AdminController : Controller
    {
        public IActionResult Dashboard()
        {
            return View();
        }

        public IActionResult Reports()
        {
            return View();
        }

        public IActionResult Approval()
        {
            return View();
        }

        public IActionResult Pets()
        {
            return View();
        }

        public IActionResult LowRating()
        {
            return View();
        }

        public IActionResult ActivityLog()
        {
            return View();
        }

        public IActionResult Payments()
        {
            return View();
        }

        public IActionResult Payroll()
        {
            return View();
        }

        public IActionResult Schedule() {
            return View();
        }

        public IActionResult Settings()
        {
            return View();
        }
    }
}
