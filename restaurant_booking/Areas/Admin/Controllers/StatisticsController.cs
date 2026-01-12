using Microsoft.AspNetCore.Mvc;
using restaurant_booking.data;

using System;
using System.Linq;

namespace restaurant_booking.Areas.Admin.Controllers
{
    [Area("Admin")]

    public class StatisticsController : Controller
    {
        private readonly RestaurantBookingContext _context;

        public StatisticsController(RestaurantBookingContext context)
        {
            _context = context;
        }

        public IActionResult Index(List<int> months, List<int> years)
        {
            var payments = _context.Payments.AsQueryable();

            // Current year for the year list
            var currentYear = DateTime.Now.Year;

            // Prepare the year list (same as in the view)
            var yearList = Enumerable.Range(2010, currentYear - 2010 + 1)
                                     .Union(new[] { 2009, 2011 })
                                     .Distinct()
                                     .OrderByDescending(y => y)
                                     .ToList();

            // Use selected years if provided, otherwise use all years
            var selectedYears = years != null && years.Any() ? years : yearList;
            var selectedMonths = months != null && months.Any() ? months : Enumerable.Range(1, 12).ToList();

            // Lọc theo năm
            if (selectedYears.Any())
            {
                payments = payments.Where(p => p.CreatedAt.HasValue && selectedYears.Contains(p.CreatedAt.Value.Year));
            }

            // Lọc theo tháng
            if (selectedMonths.Any())
            {
                payments = payments.Where(p => p.CreatedAt.HasValue && selectedMonths.Contains(p.CreatedAt.Value.Month));
            }

            // Calculate total revenue
            var totalRevenue = payments.Sum(p => (decimal?)p.Amount) ?? 0;

            // Fetch monthly revenue for the chart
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

            // Structure the data as Dictionary<year, List<monthly revenues>>
            var monthlyRevenue = new Dictionary<int, List<decimal>>();
            foreach (var year in selectedYears)
            {
                var revenues = new List<decimal>(new decimal[12]); // Initialize with 0s for each month
                var yearData = monthlyRevenueQuery.Where(r => r.Year == year).ToList();

                foreach (var data in yearData)
                {
                    if (selectedMonths.Contains(data.Month))
                    {
                        revenues[data.Month - 1] = data.Revenue; // Month is 1-based, list is 0-based
                    }
                }

                monthlyRevenue[year] = revenues;
            }

            // Pass data to the view
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.SelectedMonths = selectedMonths;
            ViewBag.SelectedYears = selectedYears;
            ViewBag.YearList = yearList;
            ViewBag.MonthlyRevenue = monthlyRevenue;

            return View();
        }
    }
}
