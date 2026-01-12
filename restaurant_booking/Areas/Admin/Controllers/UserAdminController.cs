using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using restaurant_booking.data;

namespace restaurant_booking.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class UserAdminController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public UserAdminController(RestaurantBookingContext context)
        {
            _context = context;
        }
        // GET: Users
        public async Task<IActionResult> Index()
        {
            Console.WriteLine("debugggg line");

            var users = await _context.Users.ToListAsync();
            ViewBag.Title = "User List";
            return View(users);
        }

        // GET: Users/Details/5

        public async Task<IActionResult> Details(int? id)
        {
            Console.WriteLine("debugggg");
            if (id == null) return NotFound();

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            ViewBag.Title = "User Details";
            return View(user);
        }

        // GET: Users/Create
        public IActionResult Create()
        {
            ViewBag.Title = "Create New User";
            return View();
        }

        // POST: Users/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(User user)
        {
            // Check if the phone number already exists
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Phone == user.Phone);

            if (existingUser != null)
            {
                ModelState.AddModelError("Phone", "This phone number already exists.");
            }

            if (ModelState.IsValid)
            {
                _context.Add(user);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Title = "Create New User (Error)";
            return View(user);
        }

        // GET: Users/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            ViewBag.Title = "Edit User";
            return View(user);
        }

        // POST: Users/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Email,PasswordHash,Role,Phone")] User user)
        {
            if (id != user.Id) return NotFound();

            // Fetch the existing user from the database
            var existingUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (existingUser == null) return NotFound();

            // Check for duplicate phone number, excluding the current user
            if (!string.IsNullOrEmpty(user.Phone))
            {
                var phoneExists = await _context.Users
                    .AnyAsync(u => u.Phone == user.Phone && u.Id != user.Id);
                if (phoneExists)
                {
                    ModelState.AddModelError("Phone", "This phone number already exists.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Update only the fields that have changed
                    existingUser.FullName = user.FullName != existingUser.FullName ? user.FullName : existingUser.FullName;
                    existingUser.Email = user.Email != existingUser.Email ? user.Email : existingUser.Email;
                    existingUser.Phone = user.Phone != existingUser.Phone ? user.Phone : existingUser.Phone;
                    existingUser.Role = user.Role != existingUser.Role ? user.Role : existingUser.Role;
                    existingUser.PasswordHash = user.PasswordHash != existingUser.PasswordHash ? user.PasswordHash : existingUser.PasswordHash;

                    // Update PasswordHash only if a new value is provided and it's different
                    if (!string.IsNullOrEmpty(user.PasswordHash) && user.PasswordHash != existingUser.PasswordHash)
                    {
                        existingUser.PasswordHash = user.PasswordHash;
                    }

                    _context.Update(existingUser);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Users.Any(e => e.Id == user.Id))
                        return NotFound();
                    else
                        throw;
                }
            }

            ViewBag.Title = "Edit User (Error)";
            return View(user);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            ViewBag.Title = "Delete User";
            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
