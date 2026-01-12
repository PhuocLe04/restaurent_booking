using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace restaurant_booking.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HomeAdminController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public HomeAdminController(RestaurantBookingContext context)
        {
            _context = context;
        }
        public IActionResult Index(List<int> months, List<int> years)
        {
            var payments = _context.Payments.AsQueryable();

            // Thống kê số tài khoản
            var totalAccounts = _context.Users.Count();
            var currentYear = DateTime.Now.Year;
            var accountsInCurrentYear = _context.Users
                .Where(a => a.CreatedAt.HasValue && a.CreatedAt.Value.Year == currentYear)
                .Count();

            // Thống kê số bàn hiện có
            var totalTables = _context.Tables.Count();

            // Prepare the year list
            var yearList = Enumerable.Range(2010, currentYear - 2010 + 1)
                                     .Union(new[] { 2009, 2011 })
                                     .Distinct()
                                     .OrderByDescending(y => y)
                                     .ToList();

            // Use selected years if provided, otherwise use all years
            var selectedYears = years != null && years.Any() ? years : yearList;
            // Use selected months if provided, otherwise default to NONE (empty list) on initial load
            var selectedMonths = months != null && months.Any() ? months : new List<int>();


            // Filter by year
            if (selectedYears.Any())
            {
                payments = payments.Where(p => p.CreatedAt.HasValue && selectedYears.Contains(p.CreatedAt.Value.Year));
            }

            // Filter by month (only if months are selected)
            if (selectedMonths.Any())
            {
                payments = payments.Where(p => p.CreatedAt.HasValue && selectedMonths.Contains(p.CreatedAt.Value.Month));
            }

            // Calculate total revenue in USD
            var totalRevenue = payments.Sum(p => (decimal?)p.Amount) ?? 0;


            // Fetch monthly revenue for the chart (in VNĐ, then convert to USD)
            var monthlyRevenueQuery = _context.Payments
                .Where(p => p.CreatedAt.HasValue && selectedYears.Contains(p.CreatedAt.Value.Year))
                .GroupBy(p => new { p.CreatedAt.Value.Year, p.CreatedAt.Value.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Revenue = g.Sum(p => (decimal?)p.Amount) ?? 0
                })
                .ToList();

            // Structure the data as Dictionary<year, List<monthly revenues>> in USD
            var monthlyRevenue = new Dictionary<int, List<decimal>>();
            foreach (var year in selectedYears)
            {
                var revenues = new List<decimal>(new decimal[12]); // Initialize with 0s for each month
                var yearData = monthlyRevenueQuery.Where(r => r.Year == year).ToList();

                foreach (var data in yearData)
                {
                    // Only include revenue for selected months (or all months if none selected)
                    if (!selectedMonths.Any() || selectedMonths.Contains(data.Month))
                    {
                        revenues[data.Month - 1] = data.Revenue; // Month is 1-based, list is 0-based
                    }
                }

                monthlyRevenue[year] = revenues;
            }

            // Truyền dữ liệu vào ViewBag
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.TotalAccounts = totalAccounts;
            ViewBag.AccountsInCurrentYear = accountsInCurrentYear;
            ViewBag.TotalTables = totalTables;
            ViewBag.SelectedMonths = selectedMonths;
            ViewBag.SelectedYears = selectedYears;
            ViewBag.YearList = yearList;
            ViewBag.MonthlyRevenue = monthlyRevenue;

            return View();
        }
    }
}
