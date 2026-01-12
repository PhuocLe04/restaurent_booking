using Microsoft.AspNetCore.Mvc;
using restaurant_booking.data;

namespace restaurant_booking.Controllers
{
    public class OrderController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public OrderController(RestaurantBookingContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public IActionResult Create(int reservationId)
        {
            // Lưu reservationId vào Session để dùng ở POST
            HttpContext.Session.SetInt32("ReservationId", reservationId);

            var menuItems = _context.MenuItems
                .Where(m => m.Available == true)
                .ToList();

            return View(menuItems);
        }

        [HttpPost]
        public IActionResult Create(List<int> menuItemIds, List<int> quantities)
        {
            int? reservationId = HttpContext.Session.GetInt32("ReservationId");

            if (reservationId == null)
            {
                TempData["ErrorMessage"] = "Reservation not found.";
                return RedirectToAction("Index", "Reservation");
            }

            if (menuItemIds == null || quantities == null || menuItemIds.Count != quantities.Count)
            {
                ModelState.AddModelError("", "Invalid order submission.");
                var menuItems = _context.MenuItems.Where(m => m.Available == true).ToList();
                return View(menuItems);
            }

            for (int i = 0; i < menuItemIds.Count; i++)
            {
                if (quantities[i] <= 0) continue;

                var menuItem = _context.MenuItems.FirstOrDefault(m => m.Id == menuItemIds[i]);
                if (menuItem == null) continue;

                var order = new Order
                {
                    ReservationId = reservationId.Value,
                    MenuItemId = menuItem.Id,
                    Quantity = quantities[i],
                    TotalPrice = menuItem.Price * quantities[i],
                    Status = "Pending"
                };

                _context.Orders.Add(order);
            }

            _context.SaveChanges();
            TempData["SuccessMessage"] = "Order(s) placed successfully!";
            return RedirectToAction("Details", "Table", new { id = reservationId.Value });
        }
    }
}
