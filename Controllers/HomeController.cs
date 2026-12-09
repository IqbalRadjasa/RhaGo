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

    [HttpGet]
    public async Task<IActionResult> SearchSuggestions(string? q)
    {
        var term = q?.Trim();
        if (string.IsNullOrWhiteSpace(term) || term.Length < 1)
        {
            return Json(Array.Empty<object>());
        }

        var matches = await _context.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive &&
                (p.Name.Contains(term) ||
                 (p.Description != null && p.Description.Contains(term)) ||
                 (p.Category != null && p.Category.Name.Contains(term))))
            .OrderByDescending(p => p.IsFeatured)
            .ThenBy(p => p.Name)
            .Take(6)
            .Select(p => new
            {
                p.Id,
                p.Name,
                Category = p.Category != null ? p.Category.Name : "Uncategorized",
                p.Price,
                p.ImageUrl
            })
            .ToListAsync();

        return Json(matches);
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? q)
    {
        var term = q?.Trim() ?? string.Empty;

        var query = _context.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(p =>
                p.Name.Contains(term) ||
                (p.Description != null && p.Description.Contains(term)) ||
                (p.Category != null && p.Category.Name.Contains(term)));
        }

        var results = await query
            .OrderByDescending(p => p.IsFeatured)
            .ThenBy(p => p.Name)
            .ToListAsync();

        ViewBag.SearchQuery = term;
        return View(results);
    }

    public async Task<IActionResult> Index(int? categoryId, string? search)
    {
        var featuredProducts = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.IsFeatured && p.Category != null && p.Category.IsActive)
            .OrderByDescending(p => p.Id)
            .Take(10)
            .ToListAsync();

        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var query = _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.Category != null && p.Category.IsActive);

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

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive && p.Category != null && p.Category.IsActive);

        if (product is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            ViewBag.NotFoundMessage = "This product is no longer available or does not exist.";
            return View("NotFound");
        }

        var relatedProducts = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive
                     && p.Category != null
                     && p.Category.IsActive
                     && p.CategoryId == product.CategoryId
                     && p.Id != product.Id)
            .OrderByDescending(p => p.IsFeatured)
            .ThenBy(p => p.Name)
            .Take(4)
            .ToListAsync();

        ViewBag.RelatedProducts = relatedProducts;
        return View(product);
    }

    [HttpGet]
    public async Task<IActionResult> Catalog(
        int? categoryId = null,
        string? search = null,
        string sort = "newest",
        int page = 1)
    {
        const int pageSize = 12;
        page = Math.Max(1, page);

        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var query = _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.Category != null && p.Category.IsActive);

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term) ||
                (p.Description != null && p.Description.Contains(term)) ||
                (p.Category != null && p.Category.Name.Contains(term)));
        }

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price).ThenByDescending(p => p.Id),
            "price_desc" => query.OrderByDescending(p => p.Price).ThenByDescending(p => p.Id),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.Id)
        };

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Min(page, totalPages);

        var products = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewData["Categories"] = categories;
        ViewData["SelectedCategoryId"] = categoryId;
        ViewData["Search"] = search ?? string.Empty;
        ViewData["Sort"] = sort;
        ViewData["CurrentPage"] = page;
        ViewData["TotalPages"] = totalPages;
        ViewData["TotalItems"] = totalItems;

        return View(products);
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

    [HttpGet("/Home/StatusCode/{statusCode:int}")]
    public IActionResult StatusCode(int statusCode)
    {
        Response.StatusCode = statusCode;
        ViewBag.StatusCode = statusCode;

        if (statusCode == StatusCodes.Status404NotFound)
        {
            return View("NotFound");
        }

        return View("StatusError");
    }
}
