using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using restaurant_booking.data;

namespace restaurant_booking.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class MenuAdminController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public MenuAdminController(RestaurantBookingContext context)
        {
            _context = context;
        }

        // GET: Admin/MenuAdmin/Index
        public async Task<IActionResult> Index()
        {
            var items = await _context.MenuItems.ToListAsync();
            return View(items);
        }

        // GET: Admin/MenuAdmin/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var item = await _context.MenuItems.FirstOrDefaultAsync(m => m.Id == id);
            if (item == null) return NotFound();

            return View(item);
        }

        // GET: Admin/MenuAdmin/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/MenuAdmin/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Description,Price,Category,Available,Image")] MenuItem menuItem)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra nếu có ảnh được tải lên và xử lý
                if (Request.Form.Files.Count > 0)
                {
                    var file = Request.Form.Files[0];
                    if (file.Length > 0)
                    {
                        using (var memoryStream = new MemoryStream())
                        {
                            await file.CopyToAsync(memoryStream);
                            menuItem.Image = Convert.ToBase64String(memoryStream.ToArray()); // Chuyển ảnh thành Base64
                        }
                    }
                }

                _context.Add(menuItem);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(menuItem);
        }

        // GET: Admin/MenuAdmin/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var item = await _context.MenuItems.FindAsync(id);
            if (item == null) return NotFound();

            return View(item);
        }

        // POST: Admin/MenuAdmin/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Price,Category,Available,Image")] MenuItem menuItem)
        {
            if (id != menuItem.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Lấy menu item hiện tại từ cơ sở dữ liệu
                    var existingMenuItem = await _context.Set<MenuItem>().AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
                    if (existingMenuItem == null) return NotFound();

                    // Nếu có ảnh mới thì cập nhật
                    if (Request.Form.Files.Count > 0)
                    {
                        var file = Request.Form.Files[0];
                        if (file.Length > 0)
                        {
                            using (var memoryStream = new MemoryStream())
                            {
                                await file.CopyToAsync(memoryStream);
                                menuItem.Image = Convert.ToBase64String(memoryStream.ToArray()); // Ảnh mới
                            }
                        }
                    }
                    else
                    {
                        // Nếu không có ảnh mới, giữ ảnh cũ
                        menuItem.Image = existingMenuItem.Image;
                    }

                    _context.Update(menuItem);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Set<MenuItem>().Any(m => m.Id == id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }

            return View(menuItem);
        }

        // GET: Admin/MenuAdmin/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var item = await _context.MenuItems.FirstOrDefaultAsync(m => m.Id == id);
            if (item == null) return NotFound();

            return View(item);
        }

        // POST: Admin/MenuAdmin/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await _context.MenuItems.FindAsync(id);
            if (item != null)
            {
                _context.MenuItems.Remove(item);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool MenuItemExists(int id)
        {
            return _context.MenuItems.Any(e => e.Id == id);
        }
    }
}
