using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using RhaGo.Data;
using RhaGo.Models;
using RhaGo.Models.ViewModels;

namespace RhaGo.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int? categoryId, string? search)
    {
        var featuredProducts = await _context.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.IsFeatured)
            .OrderByDescending(p => p.Id)
            .Take(10)
            .ToListAsync();

        var categories = await _context.Categories
            .OrderBy(c => c.Name)
            .ToListAsync();

        var query = _context.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive);

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term) ||
                (p.Description != null && p.Description.Contains(term)));
        }

        var products = await query
            .OrderByDescending(p => p.Id)
            .ToListAsync();

        var viewModel = new HomeIndexViewModel
        {
            Categories = categories,
            Products = products,
            FeaturedProducts = featuredProducts,
            SelectedCategoryId = categoryId,
            Search = search
        };

        return View(viewModel);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
