using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using restaurant_booking.data;

namespace restaurant_booking.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ReservationAdminController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public ReservationAdminController(RestaurantBookingContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            var reservations = _context.Reservations
                .OrderByDescending(r => r.ReservationTime) // Sort by ReservationTime in descending order
                .Select(r => new
                {
                    r.Id,
                    TableNumber = r.Table != null ? r.Table.TableNumber : "N/A",
                    ServiceName = r.Service != null ? r.Service.Name : "No",
                    r.ReservationTime,
                    r.NumGuests,
                    r.Status,
                    UserName = r.User != null ? r.User.FullName : "Private"
                })
                .ToList();

            return View(reservations);
        }
        public IActionResult Details(int id)
        {
            var reservation = _context.Reservations
                .Include(r => r.Table)
                .Include(r => r.Service)
                .Include(r => r.User)
                .FirstOrDefault(r => r.Id == id);

            if (reservation == null)
            {
                return NotFound();
            }

            return View(reservation);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            // Lấy reservation mà không sử dụng AsNoTracking()
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null) return NotFound();

            ViewBag.Title = "Edit Reservation";
            ViewBag.Tables = _context.Tables.ToList();
            ViewBag.Services = _context.Services
                .Select(s => new
                {
                    Id = s.Id,
                    Name = s.Name
                }).ToList();
            ViewBag.Users = _context.Users.ToList();
            return View(reservation);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,TableId,ServiceId,UserId,ReservationTime,NumGuests,Status,Notes")] Reservation reservation)
        {
            if (id != reservation.Id) return NotFound();

            // Lấy reservation từ cơ sở dữ liệu để đảm bảo thay đổi đúng
            var existingReservation = await _context.Reservations.FindAsync(id);
            if (existingReservation == null) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Cập nhật thông tin của reservation, nếu có thay đổi
                    existingReservation.TableId = reservation.TableId != 0 ? reservation.TableId : existingReservation.TableId;
                    existingReservation.ServiceId = reservation.ServiceId != 0 ? reservation.ServiceId : existingReservation.ServiceId;
                    existingReservation.UserId = reservation.UserId != 0 ? reservation.UserId : existingReservation.UserId;
                    existingReservation.ReservationTime = reservation.ReservationTime != default ? reservation.ReservationTime : existingReservation.ReservationTime;
                    existingReservation.NumGuests = reservation.NumGuests != 0 ? reservation.NumGuests : existingReservation.NumGuests;
                    existingReservation.Status = !string.IsNullOrEmpty(reservation.Status) ? reservation.Status : existingReservation.Status;
                    existingReservation.SpecialRequest = !string.IsNullOrEmpty(reservation.SpecialRequest) ? reservation.SpecialRequest : existingReservation.SpecialRequest;

                    // Cập nhật trạng thái bàn nếu trạng thái đặt bàn thay đổi
                    var table = await _context.Tables.FirstOrDefaultAsync(t => t.Id == reservation.TableId);
                    if (table != null)
                    {
                        // Nếu trạng thái đặt bàn chuyển thành "Confirmed"
                        if (reservation.Status == "Confirmed" && reservation.ReservationTime.Date == DateTime.Today)
                        {
                            table.Status = "Reserved"; // Đánh dấu bàn là "Reserved"
                        }
                        // Nếu trạng thái đặt bàn không còn là "Confirmed"
                        else if (reservation.Status != "Confirmed")
                        {
                            table.Status = "Available"; // Đánh dấu bàn là "Available"
                        }

                        // Cập nhật bàn trong cơ sở dữ liệu
                        _context.Update(table);
                    }

                    // Cập nhật lại đối tượng đặt bàn
                    _context.Update(existingReservation);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Reservations.Any(e => e.Id == reservation.Id))
                        return NotFound();
                    else
                        throw;
                }
            }

            ViewBag.Title = "Edit Reservation (Error)";
            ViewBag.Tables = _context.Tables.ToList();
            ViewBag.Services = _context.Services.ToList();
            ViewBag.Users = _context.Users.ToList();
            return View(reservation);
        }


        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var reservation = await _context.Reservations
                .Include(r => r.Table)
                .Include(r => r.Service)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null) return NotFound();

            return View(reservation);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation != null)
            {
                _context.Reservations.Remove(reservation);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Tables = _context.Tables.Where(t => t.Status == "Available").ToList();
            ViewBag.Services = _context.Services.ToList();
            ViewBag.MenuItems = _context.MenuItems.ToList();
            ViewBag.Users = _context.Users.ToList(); // Populate users for dropdown
            return View();
        }

        [HttpPost]
        public IActionResult Create(Reservation reservation, bool orderFood = false)
        {
            reservation.CreatedAt = DateTime.UtcNow;
            reservation.Status = "Pending";
            reservation.ServiceId = reservation.ServiceId == 0 ? null : reservation.ServiceId;

            // Date validation
            if (reservation.ReservationTime.Date < DateTime.UtcNow.Date)
            {
                ModelState.AddModelError("ReservationTime", "Cannot book for past dates.");
            }

            // Duplicate reservation check
            bool isDuplicate = _context.Reservations.Any(r =>
                r.TableId == reservation.TableId &&
                r.ReservationTime == reservation.ReservationTime);

            if (isDuplicate)
            {
                ModelState.AddModelError("", "This table is already booked for the selected time.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Add the reservation
                    _context.Reservations.Add(reservation);
                    _context.SaveChanges();

                    TempData["SuccessMessage"] = "Reservation created successfully!";

                    if (orderFood)
                    {
                        // Redirect to order page with reservationId
                        return RedirectToAction("Create", "OrderAdmin", new { reservationId = reservation.Id });
                    }

                    return RedirectToAction("Index", "Reservation");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "An error occurred while creating the reservation: " + ex.Message);
                }
            }

            // If there are errors, repopulate dropdowns and return to the view
            ViewBag.Tables = _context.Tables.Where(t => t.Status == "Available").ToList();
            ViewBag.Services = _context.Services.ToList();
            ViewBag.MenuItems = _context.MenuItems.ToList();
            ViewBag.Users = _context.Users.ToList();
            return View(reservation);
        }


    }
}
