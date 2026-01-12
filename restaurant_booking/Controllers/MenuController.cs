using Microsoft.AspNetCore.Mvc;

namespace restaurant_booking.Controllers
{
    public class MenuController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public MenuController(RestaurantBookingContext context)
        {
            _context = context;
        }
        [HttpGet]
        public IActionResult Index()
        {
            var menuItems = _context.MenuItems
                .Where(m => m.Available == true)
                .ToList();

            return View(menuItems);
        }
    }
}
