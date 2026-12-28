using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReportsPortal.Core;
using ReportsPortal.Core.Entities;
using ReportsPortal.Infrastructure.Data;
using ReportsPortal.Web.Models;

namespace ReportsPortal.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class CategoriesController(AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await db.Categories.AsNoTracking()
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new { Category = c, TitleCount = c.Titles.Count })
            .Select(x => new CategoryListItem(x.Category.Id, x.Category.Name, x.Category.DisplayOrder, x.TitleCount))
            .ToListAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new CategoryFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        await ValidateUniqueNameAsync(model);
        if (!ModelState.IsValid) return View("Form", model);

        db.Categories.Add(new Category { Name = model.Name.Trim(), DisplayOrder = model.DisplayOrder });
        await db.SaveChangesAsync();
        TempData["Success"] = "CategorySaved";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        return View("Form", new CategoryFormViewModel { Id = category.Id, Name = category.Name, DisplayOrder = category.DisplayOrder });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        model.Id = id;
        await ValidateUniqueNameAsync(model);
        if (!ModelState.IsValid) return View("Form", model);

        category.Name = model.Name.Trim();
        category.DisplayOrder = model.DisplayOrder;
        await db.SaveChangesAsync();
        TempData["Success"] = "CategorySaved";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        db.Categories.Remove(category); // titles keep existing, CategoryId becomes null
        await db.SaveChangesAsync();
        TempData["Success"] = "CategoryDeleted";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateUniqueNameAsync(CategoryFormViewModel model)
    {
        var name = model.Name.Trim();
        if (await db.Categories.AnyAsync(c => c.Name == name && c.Id != model.Id))
            ModelState.AddModelError(nameof(model.Name), "CategoryNameTaken");
    }
}

public record CategoryListItem(int Id, string Name, int DisplayOrder, int TitleCount);
