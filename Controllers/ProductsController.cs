
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;

namespace InventoryManagementSystem.Controllers;

[Authorize]
public class ProductsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProductsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Display all products with search, filtering, and sorting
    public async Task<IActionResult> Index(
        string? searchString,
        int? categoryId,
        string? sortOrder)
    {
        var products = _context.Products
            .Include(p => p.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            products = products.Where(p =>
                p.Name.Contains(searchString) ||
                p.Description.Contains(searchString) ||
                p.Category!.Name.Contains(searchString));
        }

        if (categoryId.HasValue)
        {
            products = products.Where(p =>
                p.CategoryId == categoryId.Value);
        }

        ViewBag.Categories = new SelectList(
            await _context.Categories.ToListAsync(),
            "Id",
            "Name"
        );

        ViewBag.CurrentSort = sortOrder;

        products = sortOrder switch
        {
            "name" => products.OrderBy(p => p.Name),
            "price_asc" => products.OrderBy(p => p.Price),
            "price_desc" => products.OrderByDescending(p => p.Price),
            "quantity_asc" => products.OrderBy(p => p.Quantity),
            "quantity_desc" => products.OrderByDescending(p => p.Quantity),
            _ => products.OrderBy(p => p.Name)
        };

        ViewBag.SearchString = searchString;
        ViewBag.CategoryId = categoryId;

        return View(await products.ToListAsync());
    }

    // Display the create form
    public async Task<IActionResult> Create()
    {
        await LoadCategories();
        return View();
    }

    // Save a new product
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product product)
    {
        if (ModelState.IsValid)
        {
            product.Name = product.Name.Trim();

            bool duplicateName = await _context.Products
                .AnyAsync(p =>
                    p.Name.Trim().ToLower() ==
                    product.Name.ToLower());

            if (duplicateName)
            {
                ModelState.AddModelError(
                    nameof(Product.Name),
                    "A product with this name is already registered."
                );
            }
            else
            {
                _context.Products.Add(product);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Product created successfully.";

                return RedirectToAction(nameof(Index));
            }
        }

        await LoadCategories();
        return View(product);
    }

    // Display product details
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var product = await _context.Products
            .Include(p => p.Category)
            .Include(p => p.StockTransactions)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
            return NotFound();

        return View(product);
    }

    // Display the edit form
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return NotFound();

        await LoadCategories();
        return View(product);
    }

    // Save product changes
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product product)
    {
        if (id != product.Id)
            return NotFound();

        var existingProduct = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == id);

        if (existingProduct == null)
            return NotFound();

        if (ModelState.IsValid)
        {
            product.Name = product.Name.Trim();

            bool duplicateName = await _context.Products
                .AnyAsync(p =>
                    p.Id != id &&
                    p.Name.Trim().ToLower() ==
                    product.Name.ToLower());

            if (duplicateName)
            {
                ModelState.AddModelError(
                    nameof(Product.Name),
                    "A product with this name is already registered."
                );
            }
            else
            {
                // Preserve the existing stock quantity
                existingProduct.Name = product.Name;
                existingProduct.Description = product.Description;
                existingProduct.CategoryId = product.CategoryId;
                existingProduct.Price = product.Price;
                existingProduct.LowStockThreshold = product.LowStockThreshold;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Product updated successfully.";

                return RedirectToAction(nameof(Index));
            }
        }

        await LoadCategories();
        return View(product);
    }

    // Display delete confirmation with deletion checks
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var product = await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
            return NotFound();

        ViewBag.HasRegisteredAssets = await _context.Assets
            .AnyAsync(a => a.ProductId == id);

        ViewBag.HasStockHistory = await _context.StockTransactions
            .AnyAsync(t => t.ProductId == id);

        return View(product);
    }

    // Delete the selected product
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
            return NotFound();

        bool hasRegisteredAssets = await _context.Assets
            .AnyAsync(a => a.ProductId == id);

        if (hasRegisteredAssets)
        {
            TempData["Error"] =
                "This product cannot be deleted because physical assets are registered under it.";

            return RedirectToAction(nameof(Index));
        }

        bool hasStockHistory = await _context.StockTransactions
            .AnyAsync(t => t.ProductId == id);

        if (hasStockHistory)
        {
            TempData["Error"] =
                "This product cannot be deleted because it has stock transaction history.";

            return RedirectToAction(nameof(Index));
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Product deleted successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Load categories for the product dropdown
    private async Task LoadCategories()
    {
        var categories = await _context.Categories.ToListAsync();

        ViewBag.CategoryId = new SelectList(
            categories,
            "Id",
            "Name"
        );
    }
}
