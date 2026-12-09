using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RhaGo.Data;
using RhaGo.Models;
using RhaGo.Services;
using RhaGo.ViewModels;

namespace RhaGo.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly AppDbContext _context;
    private readonly ICartService _cartService;

    public CheckoutController(AppDbContext context, ICartService cartService)
    {
        _context = context;
        _cartService = cartService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var cart = _cartService.GetCart();
        if (!cart.Any())
        {
            return RedirectToAction("Index", "Cart");
        }

        var vm = new CheckoutViewModel
        {
            RecipientName = User.Identity?.Name ?? string.Empty,
            CartItems = cart
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel model)
    {
        var cart = _cartService.GetCart();
        if (!cart.Any())
        {
            return RedirectToAction("Index", "Cart");
        }

        model.CartItems = cart;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var productIds = cart.Select(c => c.ProductId).Distinct().ToList();
            var dbProducts = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            var orderItems = new List<OrderItem>();
            decimal totalAmount = 0m;

            foreach (var cartItem in cart)
            {
                if (!dbProducts.TryGetValue(cartItem.ProductId, out var product) || !product.IsActive)
                {
                    ModelState.AddModelError(string.Empty, $"\"{cartItem.ProductName}\" is no longer available.");
                    await transaction.RollbackAsync();
                    return View(model);
                }

                if (product.Stock < cartItem.Quantity)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Insufficient stock for \"{product.Name}\". Available: {product.Stock}.");
                    await transaction.RollbackAsync();
                    return View(model);
                }

                product.Stock -= cartItem.Quantity;

                var subtotal = product.Price * cartItem.Quantity;
                totalAmount += subtotal;

                orderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.Price,
                    Quantity = cartItem.Quantity,
                    Subtotal = subtotal
                });
            }

            var order = new Order
            {
                OrderNumber = GenerateOrderNumber(),
                UserId = userId,
                RecipientName = model.RecipientName.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                ShippingAddress = model.ShippingAddress.Trim(),
                Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
                TotalAmount = totalAmount,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow,
                OrderItems = orderItems
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _cartService.ClearCart();
            return RedirectToAction(nameof(Confirmation), new { id = order.Id });
        }
        catch
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty, "An error occurred while placing your order. Please try again.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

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

    private static string GenerateOrderNumber()
    {
        return $"RHG-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
    }
}