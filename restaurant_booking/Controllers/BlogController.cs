using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace restaurant_booking.Controllers
{
    public class BlogController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public BlogController(RestaurantBookingContext context)
        {
            _context = context;
        }
        // GET: Blog
        public async Task<IActionResult> Index()
        {
            var blogs = await _context.Blogs
                .OrderByDescending(b => b.CreatedAt) // Sort by CreatedAt in descending order
                .ToListAsync();

            return View(blogs);
        }

        // GET: Blog/Detail/5
        public async Task<IActionResult> Detail(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var blog = await _context.Blogs
                .FirstOrDefaultAsync(m => m.Id == id);

            if (blog == null)
            {
                return NotFound();
            }

            return View(blog);
        }
    }
}
