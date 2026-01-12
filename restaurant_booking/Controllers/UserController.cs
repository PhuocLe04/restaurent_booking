using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using restaurant_booking.data;
using restaurant_booking.Models;


namespace restaurant_booking.Controllers
{
    public class UserController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public UserController(RestaurantBookingContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }
        ///LOGIN
        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetString("Email") != null)
            {
                return RedirectToAction("Index", "Home");
            }
            else
            {
                return View();
            }
        }

        [HttpPost]
        public IActionResult Login(User user)
        {
            // Luôn kiểm tra đăng nhập, không phụ thuộc Session
            var users = _context.Users.FirstOrDefault(x =>
                x.Email == user.Email &&
                x.PasswordHash == user.PasswordHash);

            if (users != null)
            {
                // Đăng nhập thành công, lưu Session
                HttpContext.Session.SetString("Email", users.Email);
                HttpContext.Session.SetString("Role", users.Role ?? "customer");
                HttpContext.Session.SetInt32("UserId", users.Id);

                Console.WriteLine($"User {users.Email} logged in.");

                if (users.Role == "admin")
                {
                    return RedirectToAction("Index", "HomeAdmin", new { area = "Admin" });
                }
                else
                {
                    return RedirectToAction("Index", "Home");
                }
            }
            else
            {
                // Đăng nhập thất bại
                ViewData["LoginError"] = "Invalid email or password. Please check your credentials.";
                return View("Login", user);
            }
        }


        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            HttpContext.Session.Remove("Email");
            return RedirectToAction("Index", "Home");
        }


        ///REGISTER
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Register(User user)
        {

            if (!ModelState.IsValid)
            {
                return View(user); 
            }

            var existingUser = _context.Users.FirstOrDefault(u => u.Email == user.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "Email already exists.");
                return View(user);
            }

            var newUser = new User
            {
                Email = user.Email,
                PasswordHash = user.PasswordHash,
                FullName = user.FullName,
                Phone = user.Phone,
                Role = "customer",
                CreatedAt = DateTime.UtcNow 
            };

            _context.Users.Add(newUser);
            _context.SaveChanges();

            HttpContext.Session.SetString("Email", newUser.Email);
            HttpContext.Session.SetString("Role", newUser.Role);
            HttpContext.Session.SetInt32("UserId", newUser.Id);

            return RedirectToAction("Login", "User");
        }

        ///PROFILE
         // GET: /Profile
        public async Task<IActionResult> Profile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "User");
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound("User not found.");
            }

            return View(user); // return to Profile view with user data
        }

        // GET: /Profile/Edit
        public async Task<IActionResult> Edit()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "User");
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound("User not found.");
            }

            return View(user);
        }

        // POST: /Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(User updatedUser)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null || userId != updatedUser.Id)
            {
                return Unauthorized();
            }

            if (!ModelState.IsValid)
            {
                return View(updatedUser);
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound("User not found.");
            }

            user.FullName = updatedUser.FullName;
            user.Email = updatedUser.Email;
            user.Phone = updatedUser.Phone;

            _context.Update(user);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Profile updated successfully.";
            return RedirectToAction("Profile");
        }

        // GET: /Profile/ChangePassword
        public IActionResult ChangePassword()
        {
            if (HttpContext.Session.GetInt32("UserId") == null)
            {
                return RedirectToAction("Login", "User");
            }

            return View();
        }

        // POST: /Profile/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "User");
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound("User not found.");
            }

            if (user.PasswordHash != currentPassword)
            {
                ModelState.AddModelError("", "Current password is incorrect.");
                return View();
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                ModelState.AddModelError("", "New password must be at least 6 characters.");
                return View();
            }

            user.PasswordHash = newPassword; // You should hash this
            await _context.SaveChangesAsync();

            TempData["Message"] = "Password changed successfully.";
            return RedirectToAction("Profile");
        }


    }
}