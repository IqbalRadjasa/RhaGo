using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RhaGo.Data;
using RhaGo.Models;

namespace RhaGo.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]/{id?}")]
public class CategoriesController : Controller
{
    private readonly AppDbContext _context;

    public CategoriesController(AppDbContext context)
    {
        _context = context;
    }

    private static string GenerateSlug(string name)
    {
        var lower = name.Trim().ToLowerInvariant();
        var cleaned = Regex.Replace(lower, @"[^a-z0-9\s-]", "");
        var dashed = Regex.Replace(cleaned, @"[\s-]+", "-").Trim('-');
        return string.IsNullOrWhiteSpace(dashed) ? "category" : dashed;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var categories = await _context.Categories
            .OrderByDescending(p => p.Id)
            .ToListAsync();

        return View("~/Views/Categories/Index.cshtml", categories);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View("~/Views/Categories/Create.cshtml", new Category());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category category)
    {
        category.Slug = GenerateSlug(category.Name);
        ModelState.Remove(nameof(Category.Slug));

        if (!ModelState.IsValid)
        {
            return View("~/Views/Categories/Create.cshtml", category);
        }

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        return View("~/Views/Categories/Edit.cshtml", category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category category)
    {
        if (id != category.Id)
        {
            return BadRequest();
        }

        category.Slug = GenerateSlug(category.Name);
        ModelState.Remove(nameof(Category.Slug));

        if (!ModelState.IsValid)
        {
            return View("~/Views/Categories/Edit.cshtml", category);
        }

        _context.Categories.Update(category);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category is not null)
        {
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }
}