
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;

namespace InventoryManagementSystem.Controllers;

public class AssetMaintenanceController : Controller
{
    private readonly ApplicationDbContext _context;

    public AssetMaintenanceController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Display all maintenance records
    public async Task<IActionResult> Index()
    {
        var records = await _context.AssetMaintenances
            .Include(m => m.Asset)
                .ThenInclude(a => a!.Product)
            .OrderByDescending(m => m.MaintenanceDate)
            .ToListAsync();

        return View(records);
    }

    // Display the maintenance registration form
    public async Task<IActionResult> Create()
    {
        ViewBag.Assets = await _context.Assets
            .Include(a => a.Product)
            .Where(a => a.Status == "Available")
            .OrderBy(a => a.AssetTag)
            .ToListAsync();

        return View();
    }

    // Register an asset for maintenance
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int assetId,
        string maintenanceReason)
    {
        if (string.IsNullOrWhiteSpace(maintenanceReason))
        {
            ModelState.AddModelError(
                "maintenanceReason",
                "Please enter the maintenance reason.");
        }

        var asset = await _context.Assets
            .FirstOrDefaultAsync(a => a.Id == assetId);

        if (asset == null)
        {
            ModelState.AddModelError(
                "assetId",
                "The selected asset could not be found.");
        }
        else if (asset.Status != "Available")
        {
            ModelState.AddModelError(
                "assetId",
                "Only available assets can be sent for maintenance.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Assets = await _context.Assets
                .Include(a => a.Product)
                .Where(a => a.Status == "Available")
                .OrderBy(a => a.AssetTag)
                .ToListAsync();

            return View();
        }

        var maintenance = new AssetMaintenance
        {
            AssetId = assetId,
            MaintenanceReason = maintenanceReason.Trim(),
            MaintenanceDate = DateTime.UtcNow,
            Status = "In Progress"
        };

        asset!.Status = "Maintenance";

        _context.AssetMaintenances.Add(maintenance);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Asset successfully sent for maintenance.";

        return RedirectToAction(nameof(Index));
    }

    // Complete a maintenance record
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(
        int id,
        string? repairNotes)
    {
        var maintenance = await _context.AssetMaintenances
            .Include(m => m.Asset)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (maintenance == null)
        {
            return NotFound();
        }

        if (maintenance.Status != "In Progress")
        {
            TempData["Error"] =
                "This maintenance record has already been completed.";

            return RedirectToAction(nameof(Index));
        }

        maintenance.Status = "Completed";
        maintenance.CompletionDate = DateTime.UtcNow;
        maintenance.RepairNotes = repairNotes?.Trim();

        if (maintenance.Asset != null)
        {
            maintenance.Asset.Status = "Available";
        }

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Maintenance completed. The asset is now available.";

        return RedirectToAction(nameof(Index));
    }
}
