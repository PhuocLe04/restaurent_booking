using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using restaurant_booking.data;

namespace restaurant_booking.Areas.Admin.Controllers
{
    [Area("Admin")]

    public class BlogAdminController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public BlogAdminController(RestaurantBookingContext context)
        {
            _context = context;
        }
        // GET: Blog
        public async Task<IActionResult> Index()
        {
            var blogs = await _context.Set<Blog>().ToListAsync();
            return View(blogs);
        }

        // GET: Blog/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var blog = await _context.Set<Blog>().FirstOrDefaultAsync(b => b.Id == id);
            if (blog == null) return NotFound();

            return View(blog);
        }

        // GET: Blog/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Blog/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Content,ImageUrl,CreatedAt,UpdatedAt")] Blog blog, IFormFile? ImageFile)
        {
            // Lấy UserId từ session
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                // Nếu người dùng chưa đăng nhập, chuyển hướng đến trang login
                return RedirectToAction("Login", "Account");
            }

            if (ModelState.IsValid)
            {
                // Gán giá trị UserId và các trường thời gian
                blog.UserId = userId;
                blog.CreatedAt = DateTime.Now;
                blog.UpdatedAt = DateTime.Now;

                if (Request.Form.Files.Count > 0)
                {
                    var file = Request.Form.Files[0];
                    if (file.Length > 0)
                    {
                        using (var memoryStream = new MemoryStream())
                        {
                            await file.CopyToAsync(memoryStream);
                            blog.ImageUrl = Convert.ToBase64String(memoryStream.ToArray()); // Chuyển ảnh thành Base64
                        }
                    }
                }

                // Thêm blog vào cơ sở dữ liệu và lưu
                _context.Add(blog);
                await _context.SaveChangesAsync();

                // Chuyển hướng đến danh sách blog sau khi tạo thành công
                return RedirectToAction(nameof(Index));
            }

            // Nếu có lỗi trong model, trả về view và hiển thị lỗi
            return View(blog);
        }

        // GET: Blog/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var blog = await _context.Set<Blog>().FindAsync(id);
            if (blog == null) return NotFound();

            return View(blog);
        }

        // POST: Blog/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Content,ImageUrl,UserId")] Blog blog, IFormFile? ImageFile)
        {
            if (id != blog.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Lấy blog hiện tại từ cơ sở dữ liệu (không thay đổi CreatedAt)
                    var existingBlog = await _context.Set<Blog>().AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
                    if (existingBlog == null) return NotFound();

                    // Bảo vệ CreatedAt và chỉ thay đổi UpdatedAt
                    blog.CreatedAt = existingBlog.CreatedAt;  // Không thay đổi CreatedAt
                    blog.UpdatedAt = DateTime.Now;  // Cập nhật UpdatedAt

                    // Kiểm tra nếu có ảnh mới được tải lên và xử lý
                    if (Request.Form.Files.Count > 0)
                    {
                        var file = Request.Form.Files[0];
                        if (file.Length > 0)
                        {
                            using (var memoryStream = new MemoryStream())
                            {
                                await file.CopyToAsync(memoryStream);
                                blog.ImageUrl = Convert.ToBase64String(memoryStream.ToArray()); // Chuyển ảnh thành Base64
                            }
                        }
                    }
                    else
                    {
                        // Nếu không có ảnh mới, giữ nguyên ảnh cũ
                        blog.ImageUrl = existingBlog.ImageUrl;
                    }

                    _context.Update(blog);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Set<Blog>().Any(b => b.Id == id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(blog);
        }

        // GET: Blog/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var blog = await _context.Set<Blog>().FirstOrDefaultAsync(b => b.Id == id);
            if (blog == null) return NotFound();

            return View(blog);
        }

        // POST: Blog/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var blog = await _context.Set<Blog>().FindAsync(id);
            if (blog != null)
            {
                _context.Set<Blog>().Remove(blog);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
