using Microsoft.EntityFrameworkCore;
using DosamaniaApi.Data;
using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;

namespace DosamaniaApi.Services;

public class ReportsService : IReportsService
{
    private readonly DosamaniaDbContext _db;
    private readonly ITableCleanupService _cleanupService;

    public ReportsService(DosamaniaDbContext db, ITableCleanupService cleanupService)
    {
        _db = db;
        _cleanupService = cleanupService;
    }

    public async Task<DailySummaryDto> GetDailySummaryAsync(string? date, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);

        DateTime targetDate;
        if (!string.IsNullOrEmpty(date) && DateTime.TryParse(date, out var parsed))
        {
            targetDate = parsed.Date;
        }
        else
        {
            targetDate = DateTime.UtcNow.Date;
        }

        var start = targetDate;
        var end = start.AddDays(1);

        var bills = await _db.Bills
            .Where(b => b.CreatedAt >= start && b.CreatedAt < end)
            .ToListAsync(cancellationToken);

        var totalRevenue = bills.Where(b => b.IsPaid).Sum(b => b.AmountReceived ?? b.TotalAmount);
        var cashRevenue = bills.Where(b => b.IsPaid && (string.Equals(b.PaymentMethod, "cash", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(b.PaymentMethod))).Sum(b => b.AmountReceived ?? b.TotalAmount);
        var upiRevenue = bills.Where(b => b.IsPaid && string.Equals(b.PaymentMethod, "upi", StringComparison.OrdinalIgnoreCase)).Sum(b => b.AmountReceived ?? b.TotalAmount);
        var paidBills = bills.Count(b => b.IsPaid);
        var unpaidBills = bills.Count(b => !b.IsPaid);

        var totalExpenses = await _db.Expenses
            .Where(e => e.Date >= start && e.Date < end)
            .SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0;

        var todayOrders = await _db.Orders
            .Where(o => o.CreatedAt >= start && o.CreatedAt < end)
            .CountAsync(cancellationToken);

        var topDishes = await _db.OrderItems
            .Include(oi => oi.Product).ThenInclude(p => p!.Category)
            .Include(oi => oi.Order)
            .Where(oi => oi.Order.CreatedAt >= start && oi.Order.CreatedAt < end)
            .GroupBy(oi => new
            {
                ProductId = oi.ProductId ?? 0,
                Name = oi.ProductId == null ? (oi.CustomName ?? "Custom Item") : oi.Product!.Name,
                CategoryName = oi.ProductId == null ? "CUSTOM" : oi.Product!.Category.Name
            })
            .Select(g => new TopDishDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.Name,
                CategoryName = g.Key.CategoryName,
                TotalQuantity = g.Sum(x => x.Quantity),
                TotalRevenue = g.Sum(x => x.Quantity * x.UnitPrice)
            })
            .OrderByDescending(d => d.TotalQuantity)
            .Take(10)
            .ToListAsync(cancellationToken);

        var categoryBreakdown = await _db.OrderItems
            .Include(oi => oi.Product).ThenInclude(p => p!.Category)
            .Include(oi => oi.Order)
            .Where(oi => oi.Order.CreatedAt >= start && oi.Order.CreatedAt < end)
            .GroupBy(oi => oi.ProductId == null ? "CUSTOM" : oi.Product!.Category.Name)
            .Select(g => new CategoryRevenueDto
            {
                CategoryName = g.Key,
                Revenue = g.Sum(x => x.Quantity * x.UnitPrice),
                ItemCount = g.Sum(x => x.Quantity)
            })
            .OrderByDescending(c => c.Revenue)
            .ToListAsync(cancellationToken);

        var hourlyOrders = await _db.Orders
            .Where(o => o.CreatedAt >= start && o.CreatedAt < end)
            .GroupBy(o => o.CreatedAt.Hour)
            .Select(g => new HourlyOrderDto
            {
                Hour = g.Key,
                OrderCount = g.Count(),
                Revenue = 0
            })
            .OrderBy(h => h.Hour)
            .ToListAsync(cancellationToken);

        return new DailySummaryDto
        {
            Date = targetDate,
            TotalRevenue = totalRevenue,
            CashRevenue = cashRevenue,
            UpiRevenue = upiRevenue,
            TotalExpenses = totalExpenses,
            NetProfit = totalRevenue - totalExpenses,
            TotalOrders = todayOrders,
            TotalBills = bills.Count,
            PaidBills = paidBills,
            UnpaidBills = unpaidBills,
            AverageOrderValue = todayOrders > 0 ? totalRevenue / todayOrders : 0,
            TopDishes = topDishes,
            CategoryBreakdown = categoryBreakdown,
            HourlyOrders = hourlyOrders
        };
    }

    public async Task<DateRangeReportDto> GetRangeReportAsync(string? startDate, string? endDate, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);

        DateTime start;
        DateTime end;

        if (!string.IsNullOrEmpty(startDate) && DateTime.TryParse(startDate, out var parsedStart))
        {
            start = parsedStart.Date;
        }
        else
        {
            start = DateTime.UtcNow.Date;
        }

        if (!string.IsNullOrEmpty(endDate) && DateTime.TryParse(endDate, out var parsedEnd))
        {
            end = parsedEnd.Date.AddDays(1);
        }
        else
        {
            end = start.AddDays(1);
        }

        var bills = await _db.Bills
            .Include(b => b.Order)
            .Include(b => b.DiningTable)
            .Where(b => b.CreatedAt >= start && b.CreatedAt < end)
            .ToListAsync(cancellationToken);

        var totalRevenue = bills.Where(b => b.IsPaid).Sum(b => b.AmountReceived ?? b.TotalAmount);
        var cashRevenue = bills.Where(b => b.IsPaid && (string.Equals(b.PaymentMethod, "cash", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(b.PaymentMethod))).Sum(b => b.AmountReceived ?? b.TotalAmount);
        var upiRevenue = bills.Where(b => b.IsPaid && string.Equals(b.PaymentMethod, "upi", StringComparison.OrdinalIgnoreCase)).Sum(b => b.AmountReceived ?? b.TotalAmount);
        var paidBillsCount = bills.Count(b => b.IsPaid);
        var unpaidBillsCount = bills.Count(b => !b.IsPaid);

        var dineInBills = bills.Where(b => b.DiningTableId.HasValue && b.IsPaid).ToList();
        var takeawayBills = bills.Where(b => !b.DiningTableId.HasValue && b.IsPaid).ToList();

        var dineInRevenue = dineInBills.Sum(b => b.AmountReceived ?? b.TotalAmount);
        var takeawayRevenue = takeawayBills.Sum(b => b.AmountReceived ?? b.TotalAmount);

        var expensesEntities = await _db.Expenses
            .Where(e => e.Date >= start && e.Date < end)
            .OrderByDescending(e => e.Date)
            .ToListAsync(cancellationToken);

        var expensesList = expensesEntities.Select(e => e.ToDto()).ToList();
        var totalExpenses = expensesList.Sum(e => e.Amount);

        var orders = await _db.Orders
            .Where(o => o.CreatedAt >= start && o.CreatedAt < end)
            .ToListAsync(cancellationToken);

        var dineInOrdersCount = orders.Count(o => o.DiningTableId.HasValue);
        var takeawayOrdersCount = orders.Count(o => !o.DiningTableId.HasValue);

        var topDishes = await _db.OrderItems
            .Include(oi => oi.Product).ThenInclude(p => p!.Category)
            .Include(oi => oi.Order)
            .Where(oi => oi.Order.CreatedAt >= start && oi.Order.CreatedAt < end)
            .GroupBy(oi => new
            {
                ProductId = oi.ProductId ?? 0,
                Name = oi.ProductId == null ? (oi.CustomName ?? "Custom Item") : oi.Product!.Name,
                CategoryName = oi.ProductId == null ? "CUSTOM" : oi.Product!.Category.Name,
                ImageUrl = oi.ProductId == null ? null : oi.Product!.ImageUrl
            })
            .Select(g => new TopDishDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.Name,
                CategoryName = g.Key.CategoryName,
                ImageUrl = g.Key.ImageUrl,
                TotalQuantity = g.Sum(x => x.Quantity),
                TotalRevenue = g.Sum(x => x.Quantity * x.UnitPrice),
                DineInQuantity = g.Where(x => !x.IsParcel).Sum(x => x.Quantity),
                ParcelQuantity = g.Where(x => x.IsParcel).Sum(x => x.Quantity)
            })
            .OrderByDescending(d => d.TotalQuantity)
            .Take(15)
            .ToListAsync(cancellationToken);

        var categoryBreakdown = await _db.OrderItems
            .Include(oi => oi.Product).ThenInclude(p => p!.Category)
            .Include(oi => oi.Order)
            .Where(oi => oi.Order.CreatedAt >= start && oi.Order.CreatedAt < end)
            .GroupBy(oi => oi.ProductId == null ? "CUSTOM" : oi.Product!.Category.Name)
            .Select(g => new CategoryRevenueDto
            {
                CategoryName = g.Key,
                Revenue = g.Sum(x => x.Quantity * x.UnitPrice),
                ItemCount = g.Sum(x => x.Quantity)
            })
            .OrderByDescending(c => c.Revenue)
            .ToListAsync(cancellationToken);

        var dailyBreakdown = new List<DailyBreakdownDto>();
        for (var d = start.Date; d < end.Date; d = d.AddDays(1))
        {
            var nextD = d.AddDays(1);
            var dayBills = bills.Where(b => b.CreatedAt >= d && b.CreatedAt < nextD && b.IsPaid).ToList();
            var dayExpenses = expensesList.Where(e => e.Date >= d && e.Date < nextD).Sum(e => e.Amount);
            var dayOrders = orders.Where(o => o.CreatedAt >= d && o.CreatedAt < nextD).ToList();

            var dayDineInRev = dayBills.Where(b => b.DiningTableId.HasValue).Sum(b => b.AmountReceived ?? b.TotalAmount);
            var dayTakeawayRev = dayBills.Where(b => !b.DiningTableId.HasValue).Sum(b => b.AmountReceived ?? b.TotalAmount);
            var dayTotalRev = dayBills.Sum(b => b.AmountReceived ?? b.TotalAmount);

            dailyBreakdown.Add(new DailyBreakdownDto
            {
                Date = d,
                TotalRevenue = dayTotalRev,
                DineInRevenue = dayDineInRev,
                TakeawayRevenue = dayTakeawayRev,
                TotalExpenses = dayExpenses,
                NetProfit = dayTotalRev - dayExpenses,
                TotalBills = dayBills.Count,
                TotalOrders = dayOrders.Count
            });
        }

        return new DateRangeReportDto
        {
            StartDate = start,
            EndDate = end.AddDays(-1),
            TotalRevenue = totalRevenue,
            CashRevenue = cashRevenue,
            UpiRevenue = upiRevenue,
            TotalExpenses = totalExpenses,
            NetProfit = totalRevenue - totalExpenses,
            DineInRevenue = dineInRevenue,
            DineInOrdersCount = dineInOrdersCount,
            DineInBillsCount = dineInBills.Count,
            TakeawayRevenue = takeawayRevenue,
            TakeawayOrdersCount = takeawayOrdersCount,
            TakeawayBillsCount = takeawayBills.Count,
            TotalBillsCount = bills.Count,
            PaidBillsCount = paidBillsCount,
            UnpaidBillsCount = unpaidBillsCount,
            DailyBreakdown = dailyBreakdown.OrderByDescending(x => x.Date).ToList(),
            TopTrendingDishes = topDishes,
            CategoryBreakdown = categoryBreakdown,
            Expenses = expensesList
        };
    }
}
