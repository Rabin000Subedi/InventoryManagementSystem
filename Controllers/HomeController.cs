
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using System.Diagnostics;
using InventoryManagementSystem.Models;

namespace InventoryManagementSystem.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var products = await _context.Products.ToListAsync();

        // Product statistics
        ViewBag.TotalProducts = products.Count;

        ViewBag.TotalCategories =
            await _context.Categories.CountAsync();

        ViewBag.TotalStock = products.Sum(p => p.Quantity);

        ViewBag.LowStockCount = products.Count(
            p => p.Quantity <= p.LowStockThreshold);

        ViewBag.LowStockProducts = products
            .Where(p => p.Quantity <= p.LowStockThreshold)
            .ToList();

        ViewBag.InventoryValue = products.Sum(
            p => p.Price * p.Quantity);

        // Recent stock transactions
        ViewBag.RecentTransactions = await _context.StockTransactions
            .Include(t => t.Product)
            .OrderByDescending(t => t.CreatedAt)
            .Take(5)
            .ToListAsync();

        // Asset statistics
        ViewBag.TotalAssets =
            await _context.Assets.CountAsync();

        ViewBag.AssignedAssets =
            await _context.Assets.CountAsync(
                a => a.Status == "Assigned");

        ViewBag.AssetsUnderMaintenance =
            await _context.Assets.CountAsync(
                a => a.Status == "Maintenance");

        ViewBag.RetiredAssets =
            await _context.Assets.CountAsync(
                a => a.Status == "Retired");

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

public IActionResult Error()
{
    return View(new ErrorViewModel
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
    });
}
    
}
