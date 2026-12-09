using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RhaGo.Data;
using RhaGo.Models;

namespace RhaGo.Controllers.Admin;

[Authorize(Roles = "Admin")]
public class AdminOrdersController : Controller
{
    private static readonly string[] AllowedStatuses =
    [
        "Pending",
        "Paid",
        "Shipped",
        "Completed",
        "Cancelled"
    ];

    private readonly AppDbContext _context;

    public AdminOrdersController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? status = null, string? search = null)
    {
        var query = _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) &&
            !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(o => o.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(o =>
                o.OrderNumber.Contains(term) ||
                o.RecipientName.Contains(term) ||
                o.PhoneNumber.Contains(term));
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        ViewData["SelectedStatus"] = string.IsNullOrWhiteSpace(status) ? "All" : status;
        ViewData["SearchTerm"] = search ?? string.Empty;
        ViewData["AllowedStatuses"] = AllowedStatuses;

        return View("~/Views/AdminOrders/Index.cshtml", orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        ViewData["AllowedStatuses"] = AllowedStatuses;
        return View("~/Views/AdminOrders/Details.cshtml", order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string newStatus, string? returnTo = null)
    {
        if (!AllowedStatuses.Contains(newStatus))
        {
            TempData["AdminOrderError"] = "Invalid order status selected.";
            return RedirectToSafeReturn(returnTo, id);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order is null)
            {
                await transaction.RollbackAsync();
                Response.StatusCode = StatusCodes.Status404NotFound;
                return View("NotFound");
            }

            if (string.Equals(order.Status, newStatus, StringComparison.OrdinalIgnoreCase))
            {
                await transaction.CommitAsync();
                TempData["AdminOrderSuccess"] = $"Order {order.OrderNumber} is already {order.Status}.";
                return RedirectToSafeReturn(returnTo, id);
            }

            var wasCancelled = string.Equals(order.Status, "Cancelled", StringComparison.OrdinalIgnoreCase);
            var isCancelling = string.Equals(newStatus, "Cancelled", StringComparison.OrdinalIgnoreCase);

            var productIds = order.OrderItems.Select(i => i.ProductId).Distinct().ToList();
            var dbProducts = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            // Restore stock when an active order is cancelled
            if (!wasCancelled && isCancelling)
            {
                foreach (var item in order.OrderItems)
                {
                    if (dbProducts.TryGetValue(item.ProductId, out var product))
                    {
                        product.Stock += item.Quantity;
                    }
                }
            }
            // Re-deduct stock if an admin un-cancels a previously cancelled order
            else if (wasCancelled && !isCancelling)
            {
                foreach (var item in order.OrderItems)
                {
                    if (!dbProducts.TryGetValue(item.ProductId, out var product))
                    {
                        TempData["AdminOrderError"] = $"Cannot reopen {order.OrderNumber}: product \"{item.ProductName}\" no longer exists.";
                        await transaction.RollbackAsync();
                        return RedirectToSafeReturn(returnTo, id);
                    }

                    if (product.Stock < item.Quantity)
                    {
                        TempData["AdminOrderError"] = $"Cannot reopen {order.OrderNumber}: insufficient stock for \"{product.Name}\" (Available: {product.Stock}, Needed: {item.Quantity}).";
                        await transaction.RollbackAsync();
                        return RedirectToSafeReturn(returnTo, id);
                    }

                    product.Stock -= item.Quantity;
                }
            }

            order.Status = newStatus;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["AdminOrderSuccess"] = $"Order {order.OrderNumber} updated to {newStatus}.";
            return RedirectToSafeReturn(returnTo, id);
        }
        catch
        {
            await transaction.RollbackAsync();
            TempData["AdminOrderError"] = $"Failed to update status for order #{id}. Please try again.";
            return RedirectToSafeReturn(returnTo, id);
        }
    }

    private IActionResult RedirectToSafeReturn(string? returnTo, int orderId)
    {
        if (string.Equals(returnTo, "Details", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        return RedirectToAction(nameof(Index));
    }
}