
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;

namespace InventoryManagementSystem.Controllers;

public class AssetRetirementController : Controller
{
    private readonly ApplicationDbContext _context;

    public AssetRetirementController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Display all retired assets
    public async Task<IActionResult> Index()
    {
        var retirements = await _context.AssetRetirements
            .Include(r => r.Asset)
                .ThenInclude(a => a!.Product)
            .OrderByDescending(r => r.RetirementDate)
            .ToListAsync();

        return View(retirements);
    }

    // Display the asset retirement form
    public async Task<IActionResult> Create()
    {
        await LoadEligibleAssets();

        return View();
    }

    // Register an asset retirement
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int assetId,
        string retirementReason,
        string disposalMethod,
        string authorizedBy,
        string? additionalNotes)
    {
        if (string.IsNullOrWhiteSpace(retirementReason))
        {
            ModelState.AddModelError(
                "retirementReason",
                "Please enter the retirement reason.");
        }

        if (string.IsNullOrWhiteSpace(authorizedBy))
        {
            ModelState.AddModelError(
                "authorizedBy",
                "Please enter the name of the approving person.");
        }

        var validDisposalMethods = new[]
        {
            "Sold",
            "Recycled",
            "Donated",
            "Written Off"
        };

        if (!validDisposalMethods.Contains(disposalMethod))
        {
            ModelState.AddModelError(
                "disposalMethod",
                "Please select a valid disposal method.");
        }

        var asset = await _context.Assets
            .FirstOrDefaultAsync(a => a.Id == assetId);

        if (asset == null)
        {
            ModelState.AddModelError(
                "assetId",
                "The selected asset could not be found.");
        }
        else if (
            (asset.Status != "Available" && asset.Status != "Lost") ||
            asset.EmployeeId != null)
        {
            ModelState.AddModelError(
                "assetId",
                "Only available or lost, unassigned assets can be retired.");
        }

        bool alreadyRetired = await _context.AssetRetirements
            .AnyAsync(r => r.AssetId == assetId);

        if (alreadyRetired)
        {
            ModelState.AddModelError(
                "assetId",
                "This asset has already been retired.");
        }

        if (!ModelState.IsValid)
        {
            await LoadEligibleAssets();
            return View();
        }

        var retirement = new AssetRetirement
        {
            AssetId = assetId,
            RetirementReason = retirementReason.Trim(),
            DisposalMethod = disposalMethod,
            RetirementDate = DateTime.UtcNow,
            AuthorizedBy = authorizedBy.Trim(),
            AdditionalNotes = additionalNotes?.Trim()
        };

        // Remove the asset from active inventory
        // Product quantity is not increased during retirement
        asset!.Status = "Retired";

        _context.AssetRetirements.Add(retirement);

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Asset retired successfully. Its historical records have been preserved.";

        return RedirectToAction(nameof(Index));
    }

    // Load assets eligible for retirement
    private async Task LoadEligibleAssets()
    {
        ViewBag.Assets = await _context.Assets
            .Include(a => a.Product)
            .Where(a =>
                (a.Status == "Available" || a.Status == "Lost") &&
                a.EmployeeId == null)
            .OrderBy(a => a.AssetTag)
            .ToListAsync();
    }
}
