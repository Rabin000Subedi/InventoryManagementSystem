
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;

namespace InventoryManagementSystem.Controllers;

public class StockController : Controller
{
    private readonly ApplicationDbContext _context;

    private const int MaxStockQuantity = 100000;

    public StockController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Display stock transaction history
    public async Task<IActionResult> Index()
    {
        var transactions = await _context.StockTransactions
            .Include(t => t.Product)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return View(transactions);
    }

    // Display stock movement form
    public async Task<IActionResult> Create()
    {
        await LoadProducts();
        return View();
    }

    // Save stock movement
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StockTransaction transaction)
    {
        // Validate quantity
        if (transaction.Quantity < 1 ||
            transaction.Quantity > MaxStockQuantity)
        {
            ModelState.AddModelError(
                "Quantity",
                $"Quantity must be between 1 and {MaxStockQuantity:N0}.");
        }

        // Validate movement type
        if (transaction.MovementType != "Stock In" &&
            transaction.MovementType != "Stock Out")
        {
            ModelState.AddModelError(
                "MovementType",
                "Invalid stock movement type.");
        }

        // Find selected product
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == transaction.ProductId);

        if (product == null)
        {
            ModelState.AddModelError(
                "ProductId",
                "Please select a valid product.");
        }

        if (!ModelState.IsValid)
        {
            await LoadProducts();
            return View(transaction);
        }

        // Start database transaction
        await using var dbTransaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            // Reload product before updating
            product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == transaction.ProductId);

            if (product == null)
            {
                ModelState.AddModelError(
                    "ProductId",
                    "The selected product could not be found.");
            }
            else if (transaction.MovementType == "Stock In")
            {
                // Check maximum stock limit
                if (transaction.Quantity >
                    MaxStockQuantity - product.Quantity)
                {
                    ModelState.AddModelError(
                        "Quantity",
                        $"Stock quantity cannot exceed {MaxStockQuantity:N0}.");
                }
                else
                {
                    product.Quantity += transaction.Quantity;
                }
            }
            else
            {
                // Check available stock
                if (transaction.Quantity > product.Quantity)
                {
                    ModelState.AddModelError(
                        "Quantity",
                        "Not enough stock available.");
                }
                else
                {
                    product.Quantity -= transaction.Quantity;
                }
            }

            if (!ModelState.IsValid)
            {
                await dbTransaction.RollbackAsync();

                await LoadProducts();
                return View(transaction);
            }

            // Record transaction date
            transaction.CreatedAt = DateTime.UtcNow;

            // Save stock transaction
            _context.StockTransactions.Add(transaction);

            await _context.SaveChangesAsync();

            // Commit database transaction
            await dbTransaction.CommitAsync();

            TempData["Success"] =
                "Stock transaction recorded successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            await dbTransaction.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "Unable to save the stock transaction. Please try again.");
        }

        await LoadProducts();
        return View(transaction);
    }

    // Load products for dropdown
    private async Task LoadProducts()
    {
        var products = await _context.Products
            .OrderBy(p => p.Name)
            .ToListAsync();

        ViewBag.Products = new SelectList(
            products,
            "Id",
            "Name");
    }
}
