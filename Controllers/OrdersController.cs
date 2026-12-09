using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RhaGo.Data;

namespace RhaGo.Controllers;

[Authorize]
public class OrdersController : Controller
{
    private readonly AppDbContext _context;

    public OrdersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? status = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var query = _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .Where(o => o.UserId == userId);

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(o => o.Status == status);
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        ViewData["SelectedStatus"] = string.IsNullOrWhiteSpace(status) ? "All" : status;
        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

        if (order is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);
        try
        {
            if (order is null)
            {
                await transaction.RollbackAsync();
                Response.StatusCode = StatusCodes.Status404NotFound;
                return View("NotFound");
            }

            if (!string.Equals(order.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                await transaction.RollbackAsync();
                TempData["OrderError"] = $"Order {order.OrderNumber} can no longer be cancelled because its status is {order.Status}.";
                return RedirectToAction(nameof(Details), new { id = order.Id });
            }

            var productIds = order.OrderItems.Select(i => i.ProductId).Distinct().ToList();
            var dbProducts = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            foreach (var item in order.OrderItems)
            {
                if (dbProducts.TryGetValue(item.ProductId, out var product))
                {
                    product.Stock += item.Quantity;
                }
            }

            order.Status = "Cancelled";

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["OrderSuccess"] = $"Order {order.OrderNumber} has been cancelled and product stock has been restored.";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }
        catch
        {
            await transaction.RollbackAsync();
            TempData["OrderError"] = "Unable to cancel this order right now. Please try again.";
            return RedirectToAction(nameof(Details), new { id = order.Id });
        }
    }
}