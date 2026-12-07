using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RhaGo.Data;
using RhaGo.Models;

namespace RhaGo.Controllers.Admin;



[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]/{id?}")]
public class ProductsController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB

    public ProductsController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    private async Task<string?> SaveProductImageAsync(IFormFile imageFile)
    {
        var extension = Path.GetExtension(imageFile.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            ModelState.AddModelError("imageFile", "Only JPG, JPEG, PNG, and WEBP images are allowed.");
            return null;
        }

        if (imageFile.Length > MaxFileSizeBytes)
        {
            ModelState.AddModelError("imageFile", "Image size must be 2 MB or smaller.");
            return null;
        }

        var uploadFolder = Path.Combine(_environment.WebRootPath, "images", "products");
        Directory.CreateDirectory(uploadFolder);

        var fileName = $"{Guid.NewGuid()}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadFolder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await imageFile.CopyToAsync(stream);

        return $"/images/products/{fileName}";
    }

    private void DeleteProductImage(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return;
        }

        var relativePath = imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_environment.WebRootPath, relativePath);

        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    private const int MaxFeaturedProducts = 10;

    private async Task<bool> CanFeatureProductAsync(Product product, int? excludeProductId = null)
    {
        if (!product.IsFeatured)
        {
            return true;
        }

        var currentFeaturedCount = await _context.Products
            .Where(p => p.IsFeatured && (!excludeProductId.HasValue || p.Id != excludeProductId.Value))
            .CountAsync();

        if (currentFeaturedCount >= MaxFeaturedProducts)
        {
            ModelState.AddModelError(
                nameof(Product.IsFeatured),
                $"You can feature up to {MaxFeaturedProducts} products at a time. Unfeature another product first.");
            return false;
        }

        return true;
    }

    private async Task LoadCategoriesAsync(int? selectedId = null)
    {
        var categories = await _context.Categories
            .OrderBy(c => c.Name)
            .ToListAsync();

        ViewBag.CategoryId = new SelectList(categories, "Id", "Name", selectedId);
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var products = await _context.Products
            .Include(p => p.Category)
            .OrderByDescending(p => p.Id)
            .ToListAsync();

        return View("~/Views/Products/Index.cshtml", products);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadCategoriesAsync();
        return View("~/Views/Products/Create.cshtml", new Product());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product product, IFormFile? imageFile)
    {
        if (imageFile is { Length: > 0 })
        {
            var savedPath = await SaveProductImageAsync(imageFile);
            if (savedPath is null)
            {
                await LoadCategoriesAsync(product.CategoryId);
                return View("~/Views/Products/Create.cshtml", product);
            }

            product.ImageUrl = savedPath;
        }

        await CanFeatureProductAsync(product);

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(product.CategoryId);
            return View("~/Views/Products/Create.cshtml", product);
        }

        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        await LoadCategoriesAsync(product.CategoryId);
        return View("~/Views/Products/Edit.cshtml", product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product product, IFormFile? imageFile)
    {
        if (id != product.Id)
        {
            return BadRequest();
        }

        var existingProduct = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (existingProduct is null)
        {
            return NotFound();
        }

        // Preserve existing image unless a valid replacement is uploaded
        product.ImageUrl = existingProduct.ImageUrl;

        if (imageFile is { Length: > 0 })
        {
            var newImageUrl = await SaveProductImageAsync(imageFile);
            if (newImageUrl is null)
            {
                await LoadCategoriesAsync(product.CategoryId);
                return View("~/Views/Products/Edit.cshtml", product);
            }

            DeleteProductImage(existingProduct.ImageUrl);
            product.ImageUrl = newImageUrl;
        }

        await CanFeatureProductAsync(product, excludeProductId: id);

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(product.CategoryId);
            return View("~/Views/Products/Edit.cshtml", product);
        }

        _context.Products.Update(product);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is not null)
        {
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}