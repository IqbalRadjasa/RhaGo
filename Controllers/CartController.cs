using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

using RhaGo.Data;
using RhaGo.Extensions;
using RhaGo.Models;

namespace RhaGo.Controllers;

public class CartController : Controller
{
    private readonly AppDbContext _context;

    public CartController(AppDbContext context)
    {
        _context = context;
    }

    private string GetCartSessionKey()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrEmpty(userId)
            ? "RhaGo_Cart_Guest"
            : $"RhaGo_Cart_{userId}";
    }

    [HttpGet]
    public IActionResult Index()
    {
        var cart = GetCart();
        return View(cart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);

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
        var cart = GetCart();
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

        SaveCart(cart);
        TempData["CartSuccess"] = $"Added \"{product.Name}\" to your cart.";
        return RedirectToAction("Details", "Home", new { id = productId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
    {
        var cart = GetCart();
        var item = cart.FirstOrDefault(c => c.ProductId == productId);
        if (item is null)
        {
            return RedirectToAction(nameof(Index));
        }

        if (quantity <= 0)
        {
            cart.Remove(item);
            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);

        if (product is null || product.Stock <= 0)
        {
            cart.Remove(item);
        }
        else
        {
            item.UnitPrice = product.Price;
            item.Quantity = Math.Min(quantity, product.Stock);
        }

        SaveCart(cart);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int productId)
    {
        var cart = GetCart();
        var item = cart.FirstOrDefault(c => c.ProductId == productId);
        if (item is not null)
        {
            cart.Remove(item);
            SaveCart(cart);
        }

        return RedirectToAction(nameof(Index));
    }

    private List<CartItem> GetCart()
    {
        return HttpContext.Session.GetJson<List<CartItem>>(GetCartSessionKey()) ?? [];
    }

    private void SaveCart(List<CartItem> cart)
    {
        HttpContext.Session.SetJson(GetCartSessionKey(), cart);
    }
}