using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class ReportsService : IReportsService
{
    private readonly IBillRepository _billRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IExpenseRepository _expenseRepository;
    private readonly ITableCleanupService _cleanupService;

    public ReportsService(
        IBillRepository billRepository,
        IOrderRepository orderRepository,
        IExpenseRepository expenseRepository,
        ITableCleanupService cleanupService)
    {
        _billRepository = billRepository;
        _orderRepository = orderRepository;
        _expenseRepository = expenseRepository;
        _cleanupService = cleanupService;
    }

    public async Task<DailySummaryDto> GetDailySummaryAsync(string? date, CancellationToken cancellationToken = default)
    {
        await _cleanupService.ReleaseStaleUnbilledTablesAsync(cancellationToken);

        DateTime targetDate = (!string.IsNullOrEmpty(date) && DateTime.TryParse(date, out var parsed))
            ? parsed.Date
            : DateTime.UtcNow.Date;

        var start = targetDate;
        var end = start.AddDays(1);

        var bills = await _billRepository.GetByDateRangeAsync(start, end, includeOrderAndTable: false, cancellationToken);

        var totalRevenue = bills.Where(b => b.IsPaid).Sum(b => b.AmountReceived ?? b.TotalAmount);
        var cashRevenue = bills
            .Where(b => b.IsPaid && (string.Equals(b.PaymentMethod, "cash", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(b.PaymentMethod)))
            .Sum(b => b.AmountReceived ?? b.TotalAmount);
        var upiRevenue = bills
            .Where(b => b.IsPaid && string.Equals(b.PaymentMethod, "upi", StringComparison.OrdinalIgnoreCase))
            .Sum(b => b.AmountReceived ?? b.TotalAmount);
        var paidBills = bills.Count(b => b.IsPaid);
        var unpaidBills = bills.Count(b => !b.IsPaid);

        var totalExpenses = await _expenseRepository.GetTotalAmountAsync(start, end, cancellationToken);
        var todayOrders = await _orderRepository.CountByDateRangeAsync(start, end, cancellationToken);
        var topDishes = await _orderRepository.GetTopDishesAsync(start, end, limit: 10, includeExtendedMetrics: false, cancellationToken);
        var categoryBreakdown = await _orderRepository.GetCategoryBreakdownAsync(start, end, cancellationToken);
        var hourlyOrders = await _orderRepository.GetHourlyOrdersAsync(start, end, cancellationToken);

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

        DateTime start = (!string.IsNullOrEmpty(startDate) && DateTime.TryParse(startDate, out var parsedStart))
            ? parsedStart.Date
            : DateTime.UtcNow.Date;

        DateTime end = (!string.IsNullOrEmpty(endDate) && DateTime.TryParse(endDate, out var parsedEnd))
            ? parsedEnd.Date.AddDays(1)
            : start.AddDays(1);

        var bills = await _billRepository.GetByDateRangeAsync(start, end, includeOrderAndTable: true, cancellationToken);

        var totalRevenue = bills.Where(b => b.IsPaid).Sum(b => b.AmountReceived ?? b.TotalAmount);
        var cashRevenue = bills
            .Where(b => b.IsPaid && (string.Equals(b.PaymentMethod, "cash", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(b.PaymentMethod)))
            .Sum(b => b.AmountReceived ?? b.TotalAmount);
        var upiRevenue = bills
            .Where(b => b.IsPaid && string.Equals(b.PaymentMethod, "upi", StringComparison.OrdinalIgnoreCase))
            .Sum(b => b.AmountReceived ?? b.TotalAmount);
        var paidBillsCount = bills.Count(b => b.IsPaid);
        var unpaidBillsCount = bills.Count(b => !b.IsPaid);

        var dineInBills = bills.Where(b => b.DiningTableId.HasValue && b.IsPaid).ToList();
        var takeawayBills = bills.Where(b => !b.DiningTableId.HasValue && b.IsPaid).ToList();

        var dineInRevenue = dineInBills.Sum(b => b.AmountReceived ?? b.TotalAmount);
        var takeawayRevenue = takeawayBills.Sum(b => b.AmountReceived ?? b.TotalAmount);

        var expensesEntities = await _expenseRepository.GetAllAsync(start, end, cancellationToken);
        var expensesList = expensesEntities.Select(e => e.ToDto()).ToList();
        var totalExpenses = expensesList.Sum(e => e.Amount);

        var orders = await _orderRepository.GetByDateRangeAsync(start, end, cancellationToken);
        var dineInOrdersCount = orders.Count(o => o.DiningTableId.HasValue);
        var takeawayOrdersCount = orders.Count(o => !o.DiningTableId.HasValue);

        var topDishes = await _orderRepository.GetTopDishesAsync(start, end, limit: 15, includeExtendedMetrics: true, cancellationToken);
        var categoryBreakdown = await _orderRepository.GetCategoryBreakdownAsync(start, end, cancellationToken);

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
