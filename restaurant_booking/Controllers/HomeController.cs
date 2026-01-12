using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using restaurant_booking.data;
using restaurant_booking.Models;
using System.Diagnostics;

namespace restaurant_booking.Controllers
{
    public class HomeController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public HomeController(RestaurantBookingContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.MenuItems = await _context.MenuItems.ToListAsync();
            ViewBag.Services = await _context.Services.ToListAsync();
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

    }
}
