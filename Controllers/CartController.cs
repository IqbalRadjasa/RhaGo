using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RhaGo.Data;
using RhaGo.Models;
using RhaGo.Services;

namespace RhaGo.Controllers;

public class CartController : Controller
{
    private readonly AppDbContext _context;
    private readonly ICartService _cartService;

    public CartController(AppDbContext context, ICartService cartService)
    {
        _context = context;
        _cartService = cartService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var cart = _cartService.GetCart();
        return View(cart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == productId
                                  && p.IsActive
                                  && p.Category != null
                                  && p.Category.IsActive);

        if (product is null)
        {
            return NotFound();
        }

        if (product.Stock <= 0)
        {
            TempData["CartError"] = "This product is currently out of stock.";
            return RedirectToAction("Details", "Home", new { id = productId });
        }

        var safeQty = Math.Max(1, quantity);
        var cart = _cartService.GetCart();
        var existingItem = cart.FirstOrDefault(c => c.ProductId == productId);

        if (existingItem is null)
        {
            cart.Add(new CartItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.Price,
                Quantity = Math.Min(safeQty, product.Stock)
            });
        }
        else
        {
            existingItem.UnitPrice = product.Price;
            existingItem.Quantity = Math.Min(existingItem.Quantity + safeQty, product.Stock);
        }

        _cartService.SaveCart(cart);
        TempData["CartSuccess"] = $"Added \"{product.Name}\" to your cart.";
        return RedirectToAction("Details", "Home", new { id = productId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
    {
        var cart = _cartService.GetCart();
        var item = cart.FirstOrDefault(c => c.ProductId == productId);
        if (item is null)
        {
            return RedirectToAction(nameof(Index));
        }

        if (quantity <= 0)
        {
            cart.Remove(item);
            _cartService.SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == productId
                                  && p.IsActive
                                  && p.Category != null
                                  && p.Category.IsActive);

        if (product is null || product.Stock <= 0)
        {
            cart.Remove(item);
        }
        else
        {
            item.UnitPrice = product.Price;
            item.Quantity = Math.Min(quantity, product.Stock);
        }

        _cartService.SaveCart(cart);
        return RedirectToAction(nameof(Index));
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int productId)
    {
        var cart = _cartService.GetCart();
        var item = cart.FirstOrDefault(c => c.ProductId == productId);
        if (item is not null)
        {
            cart.Remove(item);
            _cartService.SaveCart(cart);
        }

        return RedirectToAction(nameof(Index));
    }
}