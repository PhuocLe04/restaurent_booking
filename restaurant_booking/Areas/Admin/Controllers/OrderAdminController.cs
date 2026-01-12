using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using restaurant_booking.data;

namespace restaurant_booking.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class OrderAdminController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public OrderAdminController(RestaurantBookingContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(o => o.MenuItem)
                .Include(o => o.Reservation)
                    .ThenInclude(r => r.User)
                .Include(o => o.Reservation)
                    .ThenInclude(r => r.Table)
                .ToListAsync();

            var groupedOrders = orders
                .GroupBy(o => o.ReservationId)
                .Select(g => new
                {
                    ReservationId = g.Key,
                    UserName = g.First().Reservation.User?.FullName ?? "N/A",
                    TableNumber = g.First().Reservation.Table?.TableNumber ?? "N/A",
                    ReservationCreatedAt = g.First().Reservation.CreatedAt,
                    Orders = g.ToList()
                })
                .OrderByDescending(g => g.ReservationCreatedAt ?? DateTime.MinValue)
                .ToList();

            return View(groupedOrders);
        }


        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var reservations = await _context.Reservations
                .Include(r => r.User)
                .Include(r => r.Table)
                .Include(r => r.Orders)
                .Where(r => !r.Orders.Any())
                .ToListAsync();

            var menuItems = await _context.MenuItems
                .Where(m => m.Available == true)
                .OrderBy(m => m.Name)
                .ToListAsync();

            if (reservations == null || !reservations.Any())
            {
                TempData["ErrorMessage"] = "No reservations without orders found. Please create a new reservation.";
                return RedirectToAction("Index");
            }

            if (menuItems == null || !menuItems.Any())
            {
                TempData["ErrorMessage"] = "No menu items available. Please add some menu items first.";
                return RedirectToAction("Index");
            }

            var reservationItems = reservations.Select(r => new SelectListItem
            {
                Value = r.Id.ToString(),
                Text = $"ID: {r.Id} | Customer: {r.User?.FullName ?? "N/A"} | Table: {r.Table?.TableNumber ?? "N/A"} | Date: {(r.CreatedAt.HasValue ? r.CreatedAt.Value.ToString("dd/MM/yyyy HH:mm") : "N/A")}"
            }).ToList();

            ViewData["Reservations"] = reservationItems;
            return View(menuItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int reservationId, List<int> menuItemIds, List<int> quantities)
        {
            var reservation = await _context.Reservations
                .Include(r => r.User)
                .Include(r => r.Table)
                .Include(r => r.Orders)
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (reservation == null)
            {
                TempData["ErrorMessage"] = "The selected reservation was not found.";
                return RedirectToAction("Index");
            }

            if (reservation.Orders.Any())
            {
                TempData["ErrorMessage"] = "The selected reservation already has orders. Please select a different reservation.";
                return RedirectToAction("Index");
            }

            if (menuItemIds == null || quantities == null || menuItemIds.Count != quantities.Count || menuItemIds.Count == 0)
            {
                ModelState.AddModelError("", "Invalid order submission. Please select at least one menu item.");

                var reservations = await _context.Reservations
                    .Include(r => r.User)
                    .Include(r => r.Table)
                    .Include(r => r.Orders)
                    .Where(r => !r.Orders.Any())
                    .ToListAsync();
                var menuItems = await _context.MenuItems
                    .Where(m => m.Available == true)
                    .OrderBy(m => m.Name)
                    .ToListAsync();

                ViewData["Reservations"] = reservations.Select(r => new SelectListItem
                {
                    Value = r.Id.ToString(),
                    Text = $"ID: {r.Id} | Customer: {r.User?.FullName ?? "N/A"} | Table: {r.Table?.TableNumber ?? "N/A"} | Date: {(r.CreatedAt.HasValue ? r.CreatedAt.Value.ToString("dd/MM/yyyy HH:mm") : "N/A")}"
                }).ToList();

                return View(menuItems);
            }

            bool hasValidOrder = false;
            List<string> invalidItems = new List<string>();

            for (int i = 0; i < menuItemIds.Count; i++)
            {
                if (quantities[i] <= 0) continue;

                var menuItem = await _context.MenuItems.FirstOrDefaultAsync(m => m.Id == menuItemIds[i]);
                if (menuItem == null || !menuItem.Available == true)
                {
                    invalidItems.Add($"Item ID: {menuItemIds[i]}");
                    continue;
                }

                var order = new Order
                {
                    ReservationId = reservationId,
                    MenuItemId = menuItem.Id,
                    Quantity = quantities[i],
                    TotalPrice = menuItem.Price * quantities[i],
                    Status = "Pending"
                };

                _context.Orders.Add(order);
                hasValidOrder = true;
            }

            if (!hasValidOrder)
            {
                string errorMessage = "No valid orders were submitted. Please select at least one menu item with a quantity greater than 0.";
                if (invalidItems.Any())
                {
                    errorMessage += $" The following items were invalid or unavailable: {string.Join(", ", invalidItems)}.";
                }
                ModelState.AddModelError("", errorMessage);

                var reservations = await _context.Reservations
                    .Include(r => r.User)
                    .Include(r => r.Table)
                    .Include(r => r.Orders)
                    .Where(r => !r.Orders.Any())
                    .ToListAsync();
                var menuItems = await _context.MenuItems
                    .Where(m => m.Available == true)
                    .OrderBy(m => m.Name)
                    .ToListAsync();

                ViewData["Reservations"] = reservations.Select(r => new SelectListItem
                {
                    Value = r.Id.ToString(),
                    Text = $"ID: {r.Id} | Customer: {r.User?.FullName ?? "N/A"} | Table: {r.Table?.TableNumber ?? "N/A"} | Date: {(r.CreatedAt.HasValue ? r.CreatedAt.Value.ToString("dd/MM/yyyy HH:mm") : "N/A")}"
                }).ToList();

                return View(menuItems);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Order(s) placed successfully!";
            return RedirectToAction("Index");
        }


        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var reservation = await _context.Reservations
                .Include(r => r.User)
                .Include(r => r.Table)
                .Include(r => r.Orders)
                    .ThenInclude(o => o.MenuItem)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null) return NotFound();

            return View(reservation);
        }


        [HttpGet]
        public async Task<IActionResult> Edit(int? reservationId)
        {
            if (reservationId == null)
            {
                return NotFound();
            }

            var orders = await _context.Orders
                .Include(o => o.MenuItem)
                .Include(o => o.Reservation)
                .Where(o => o.ReservationId == reservationId)
                .ToListAsync();

            var reservation = await _context.Reservations
                .FirstOrDefaultAsync(r => r.Id == reservationId);

            if (reservation == null)
            {
                return NotFound();
            }

            if (orders.Any(o => o.Status != "Pending"))
            {
                TempData["ErrorMessage"] = "Only orders in 'Pending' status can be edited.";
                return RedirectToAction("Details", "OrderAdmin", new { id = reservationId });
            }

            ViewData["MenuItems"] = new SelectList(_context.MenuItems.Where(m => m.Available == true), "Id", "Name");
            ViewData["ReservationId"] = reservationId;
            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int reservationId, List<int> orderIds, List<int> existingMenuItemIds, List<int> quantities, List<int> newMenuItemIds, List<int> newQuantities, List<int> deleteOrderIds)
        {
            var reservation = await _context.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId);
            if (reservation == null)
            {
                return NotFound();
            }

            var existingOrders = await _context.Orders
                .Include(o => o.MenuItem)
                .Where(o => o.ReservationId == reservationId)
                .ToListAsync();

            if (existingOrders.Any(o => o.Status != "Pending"))
            {
                TempData["ErrorMessage"] = "Only orders in 'Pending' status can be edited.";
                return RedirectToAction("Details", "OrderAdmin", new { id = reservationId });
            }

            try
            {
                if (deleteOrderIds != null && deleteOrderIds.Any())
                {
                    var ordersToDelete = existingOrders.Where(o => deleteOrderIds.Contains(o.Id)).ToList();
                    foreach (var order in ordersToDelete)
                    {
                        _context.Orders.Remove(order);
                    }
                }

                if (orderIds != null && existingMenuItemIds != null && quantities != null && orderIds.Count == quantities.Count)
                {
                    for (int i = 0; i < orderIds.Count; i++)
                    {
                        var orderId = orderIds[i];
                        var menuItemId = existingMenuItemIds[i];
                        var quantity = quantities[i];

                        var order = existingOrders.FirstOrDefault(o => o.Id == orderId && o.MenuItemId == menuItemId);
                        if (order == null) continue;

                        if (quantity <= 0)
                        {
                            _context.Orders.Remove(order);
                        }
                        else
                        {
                            var menuItem = await _context.MenuItems.FindAsync(menuItemId);
                            if (menuItem == null) continue;

                            order.Quantity = quantity;
                            order.TotalPrice = menuItem.Price * quantity;
                            _context.Update(order);
                        }
                    }
                }

                if (newMenuItemIds != null && newQuantities != null && newMenuItemIds.Count == newQuantities.Count)
                {
                    var existingMenuItemIdsSet = existingOrders.Select(o => o.MenuItemId).ToHashSet();

                    for (int i = 0; i < newMenuItemIds.Count; i++)
                    {
                        var menuItemId = newMenuItemIds[i];
                        var quantity = newQuantities[i];

                        if (menuItemId == 0 || quantity <= 0) continue;
                        if (existingMenuItemIdsSet.Contains(menuItemId))
                        {
                            var duplicatedItem = await _context.MenuItems.FindAsync(menuItemId);
                            var itemName = duplicatedItem?.Name ?? $"ID {menuItemId}";
                            ModelState.AddModelError("", $"Item '{itemName}' already exists in the order.");
                            continue;
                        }

                        var menuItem = await _context.MenuItems.FindAsync(menuItemId);
                        if (menuItem == null) continue;

                        _context.Orders.Add(new Order
                        {
                            ReservationId = reservationId,
                            MenuItemId = menuItemId,
                            Quantity = quantity,
                            TotalPrice = menuItem.Price * quantity,
                            Status = "Pending"
                        });
                        existingMenuItemIdsSet.Add(menuItemId);
                    }
                }

                if (!ModelState.IsValid)
                {
                    ViewData["MenuItems"] = new SelectList(_context.MenuItems.Where(m => m.Available == true), "Id", "Name");
                    ViewData["ReservationId"] = reservationId;
                    return View(existingOrders);
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Orders updated successfully!";
                return RedirectToAction("Details", "OrderAdmin", new { id = reservationId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"An error occurred: {ex.Message}");
            }

            ViewData["MenuItems"] = new SelectList(_context.MenuItems.Where(m => m.Available == true), "Id", "Name");
            ViewData["ReservationId"] = reservationId;
            return View(existingOrders);
        }


        [HttpGet]
        public async Task<IActionResult> Delete(int? reservationId)
        {
            if (reservationId == null) return NotFound();

            var orders = await _context.Orders
                .Include(o => o.MenuItem)
                .Include(o => o.Reservation)
                .Where(o => o.ReservationId == reservationId)
                .ToListAsync();

            if (!orders.Any()) return NotFound();

            if (orders.Any(o => o.Status != "Pending"))
            {
                TempData["ErrorMessage"] = "Only orders in 'Pending' status can be deleted.";
                return RedirectToAction("Details", new { id = reservationId });
            }

            ViewData["ReservationId"] = reservationId;
            return View(orders);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int reservationId)
        {
            var orders = await _context.Orders
                .Where(o => o.ReservationId == reservationId)
                .ToListAsync();

            if (!orders.Any()) return NotFound();

            if (orders.Any(o => o.Status != "Pending"))
            {
                TempData["ErrorMessage"] = "Only orders in 'Pending' status can be deleted.";
                return RedirectToAction("Details", new { id = reservationId });
            }

            _context.Orders.RemoveRange(orders);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "All orders for this reservation have been successfully deleted!";
            return RedirectToAction("Index");
        }
    }
}