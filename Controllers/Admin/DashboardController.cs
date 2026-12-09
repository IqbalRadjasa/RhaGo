using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RhaGo.Data;
using RhaGo.Models;

namespace RhaGo.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]/{id?}")]
public class DashboardController : Controller
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var totalRevenue = await _context.Orders
            .AsNoTracking()
            .Where(o => o.Status != "Cancelled")
            .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;

        var totalOrders = await _context.Orders
            .AsNoTracking()
            .CountAsync();

        var pendingOrders = await _context.Orders
            .AsNoTracking()
            .CountAsync(o => o.Status == "Pending");

        var totalProducts = await _context.Products
            .AsNoTracking()
            .CountAsync();

        var lowOrOutOfStockCount = await _context.Products
            .AsNoTracking()
            .CountAsync(p => p.Stock <= 5);

        var totalCategories = await _context.Categories
            .AsNoTracking()
            .CountAsync();

        var recentOrders = await _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .OrderByDescending(o => o.CreatedAt)
            .Take(6)
            .ToListAsync();

        var vm = new AdminDashboardViewModel
        {
            TotalRevenue = totalRevenue,
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            TotalProducts = totalProducts,
            LowOrOutOfStockCount = lowOrOutOfStockCount,
            TotalCategories = totalCategories,
            RecentOrders = recentOrders
        };

        return View(vm);
    }
}