using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using restaurant_booking.data;

namespace restaurant_booking.Controllers
{
    public class TableController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public TableController(RestaurantBookingContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var tables = _context.Tables.ToList();
            return View(tables);
        }


        [HttpGet]
        public IActionResult History()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            Console.WriteLine($"User ID from session: {userId}");

            if (userId == null)
            {
                return RedirectToAction("Login", "User");
            }

            var reservations = _context.Reservations
                .Where(r => r.UserId == userId)
                .Include(r => r.Table) // Include Table for TableNumber
                .Include(r => r.Service) // Include Service for ServiceName
                .OrderByDescending(r => r.CreatedAt) // Sort by CreatedAt, newest first
                .Select(r => new 
                {
                    Id = r.Id,
                    TableNumber = r.Table != null ? r.Table.TableNumber : "N/A",
                    ServiceName = r.Service != null ? r.Service.Name : "No",
                    ReservationTime = r.ReservationTime,
                    NumGuests = r.NumGuests,
                    Status = r.Status,
                    CreatedAt = r.CreatedAt
                })
                .ToList();

            return View(reservations);
        }

        [HttpGet]
        public IActionResult Create()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "User");
            }
            ViewBag.Tables = _context.Tables.Where(t => t.Status == "Available").ToList();
            ViewBag.Services = _context.Services.ToList();
            ViewBag.MenuItems = _context.MenuItems.ToList();
            return View();
        }

        [HttpPost]
        public IActionResult Create(Reservation reservation, bool orderFood = false)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "User");
            }

            reservation.UserId = userId.Value;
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
                        return RedirectToAction("Create", "Order", new { reservationId = reservation.Id });
                    }

                    return RedirectToAction("History", "Table");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "An error occurred while creating the reservation: " + ex.Message);
                }
            }

            // Nếu đến đây nghĩa là có lỗi, hiển thị lại view với model và lỗi
            ViewData["Tables"] = _context.Tables.ToList(); // nếu có dropdown chọn bàn
            ViewData["Services"] = _context.Services.ToList(); // nếu có dropdown chọn dịch vụ
            return View(reservation);
        }


        [HttpGet]
        public IActionResult Details(int id)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "User");
            }

            var reservation = _context.Reservations
                .Include(r => r.Table)
                .Include(r => r.Orders) // Include Orders
                 .ThenInclude(o => o.MenuItem) // Include MenuItem for each Order
                .FirstOrDefault(r => r.Id == id && r.UserId == userId);

            if (reservation == null)
            {
                return NotFound();
            }

            return View(reservation);
        }
        [HttpPost]
        public IActionResult CancelReservation(int reservationId)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "User");
            }

            var reservation = _context.Reservations
                .Include(r => r.Orders)
                .FirstOrDefault(r => r.Id == reservationId && r.UserId == userId);

            if (reservation == null)
            {
                return NotFound();
            }

            reservation.Status = "Canceled";

            foreach (var order in reservation.Orders)
            {
                order.Status = "Canceled";
            }

            _context.SaveChanges();

            TempData["SuccessMessage"] = "Reservation and related orders cancelled.";
            return RedirectToAction("Details", "Table", new { id = reservationId });
        }

    }
}
