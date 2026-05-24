using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawsWork.Models;
using System.Diagnostics;
using System.Reflection.Metadata.Ecma335;

namespace PawsWork.Controllers
{
    public class OwnerController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Dashboard()
        {
            return View();
        }

        public IActionResult MyPets()
        {
            return View();
        }

        public IActionResult Calendar()
        {
            return View();
        }

        public IActionResult Wallet()
        {
            return View();
        }

        public IActionResult Help()
        {
            return View();
        }

        public IActionResult ActivityLog()
        {
            return View();
        }

        public IActionResult Settings()
        {
            return View();
        }
    }
}
