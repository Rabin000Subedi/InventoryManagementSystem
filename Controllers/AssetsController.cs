
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using InventoryManagementSystem.ViewModels;

namespace InventoryManagementSystem.Controllers;

[Authorize]
public class AssetsController : Controller
{
    private readonly ApplicationDbContext _context;

    public AssetsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Display all company assets with search and filtering
    public async Task<IActionResult> Index(
        string? searchString,
        int? productId,
        string? status,
        int? employeeId)
    {
        var assetsQuery = _context.Assets
            .Include(a => a.Product)
            .ThenInclude(p => p!.Category)
            .Include(a => a.Employee)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            searchString = searchString.Trim();

            assetsQuery = assetsQuery.Where(a =>
                a.AssetTag.Contains(searchString) ||
                a.SerialNumber.Contains(searchString));
        }

        if (productId.HasValue)
        {
            assetsQuery = assetsQuery.Where(a =>
                a.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            assetsQuery = assetsQuery.Where(a =>
                a.Status == status);
        }

        if (employeeId.HasValue)
        {
            assetsQuery = assetsQuery.Where(a =>
                a.EmployeeId == employeeId.Value);
        }

        var assets = await assetsQuery
            .OrderBy(a => a.AssetTag)
            .ToListAsync();

        ViewBag.SearchString = searchString;
        ViewBag.ProductId = productId;
        ViewBag.Status = status;
        ViewBag.EmployeeId = employeeId;

        ViewBag.Products = await _context.Products
            .OrderBy(p => p.Name)
            .ToListAsync();

        ViewBag.Employees = await _context.Employees
            .OrderBy(e => e.FullName)
            .ToListAsync();

        return View(assets);
    }

    // Display complete asset details and history
    public async Task<IActionResult> Details(int id)
    {
        var asset = await _context.Assets
            .Include(a => a.Product)
            .Include(a => a.Employee)
            .Include(a => a.MaintenanceRecords)
            .Include(a => a.Retirement)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
            return NotFound();

        var assignmentHistory = await _context.AssetAssignments
            .Where(a => a.AssetId == id)
            .Include(a => a.Employee)
            .OrderByDescending(a => a.AssignedDate)
            .ToListAsync();

        ViewBag.AssignmentHistory = assignmentHistory;

        return View(asset);
    }

    // Display asset deletion confirmation
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var asset = await _context.Assets
            .Include(a => a.Product)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
            return NotFound();

        return View(asset);
    }

    // Delete an asset and restore product inventory
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var asset = await _context.Assets
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
            return NotFound();

        // Prevent deletion of retired assets
        bool hasRetirementRecord = await _context.AssetRetirements
            .AnyAsync(r => r.AssetId == id);

        if (asset.Status == "Retired" || hasRetirementRecord)
        {
            TempData["Error"] =
                "Retired assets cannot be deleted because their retirement records must be preserved.";

            return RedirectToAction(nameof(Index));
        }

        // Prevent deletion of assigned assets
        if (asset.EmployeeId != null || asset.Status == "Assigned")
        {
            TempData["Error"] =
                "Assigned assets cannot be deleted. Return the asset first.";

            return RedirectToAction(nameof(Index));
        }

        // Prevent deletion of assets currently under maintenance
        if (asset.Status == "Maintenance")
        {
            TempData["Error"] =
                "Assets under maintenance cannot be deleted. Complete maintenance first.";

            return RedirectToAction(nameof(Index));
        }

        // Prevent deletion if the asset has maintenance history
        bool hasMaintenanceHistory = await _context.AssetMaintenances
            .AnyAsync(m => m.AssetId == id);

        if (hasMaintenanceHistory)
        {
            TempData["Error"] =
                "This asset cannot be deleted because it has maintenance history.";

            return RedirectToAction(nameof(Index));
        }

        // Prevent deletion if the asset has assignment history
        bool hasAssignmentHistory = await _context.AssetAssignments
            .AnyAsync(a => a.AssetId == id);

        if (hasAssignmentHistory)
        {
            TempData["Error"] =
                "This asset cannot be deleted because it has assignment history.";

            return RedirectToAction(nameof(Index));
        }

        // Restore product inventory when deleting the asset
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == asset.ProductId);

        if (product != null)
        {
            product.Quantity++;
        }

        _context.Assets.Remove(asset);

        await _context.SaveChangesAsync();

        TempData["Success"] = "Asset deleted successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Display the asset registration form
    public async Task<IActionResult> Create()
    {
        await LoadProducts();

        return View();
    }

    // Save a newly registered asset
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Asset asset)
    {
        // Safely clean up asset identifiers
        asset.AssetTag = asset.AssetTag?.Trim() ?? string.Empty;
        asset.SerialNumber = asset.SerialNumber?.Trim() ?? string.Empty;

        // Check for duplicate asset tags
        if (!string.IsNullOrWhiteSpace(asset.AssetTag))
        {
            bool assetTagExists = await _context.Assets
                .AnyAsync(a =>
                    a.AssetTag.ToLower() ==
                    asset.AssetTag.ToLower());

            if (assetTagExists)
            {
                ModelState.AddModelError(
                    nameof(Asset.AssetTag),
                    "This asset tag is already registered.");
            }
        }

        // Check for duplicate serial numbers
        if (!string.IsNullOrWhiteSpace(asset.SerialNumber))
        {
            bool serialNumberExists = await _context.Assets
                .AnyAsync(a =>
                    a.SerialNumber.ToLower() ==
                    asset.SerialNumber.ToLower());

            if (serialNumberExists)
            {
                ModelState.AddModelError(
                    nameof(Asset.SerialNumber),
                    "This serial number is already registered.");
            }
        }

        // Find the selected product
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == asset.ProductId);

        if (product == null)
        {
            ModelState.AddModelError(
                nameof(Asset.ProductId),
                "Please select a valid equipment type.");
        }
        else if (product.Quantity <= 0)
        {
            ModelState.AddModelError(
                nameof(Asset.ProductId),
                "No available inventory for this product.");
        }

        if (ModelState.IsValid)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Reload product before updating inventory
                product = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id == asset.ProductId);

                if (product == null || product.Quantity <= 0)
                {
                    await transaction.RollbackAsync();

                    ModelState.AddModelError(
                        nameof(Asset.ProductId),
                        "No available inventory for this product.");
                }
                else
                {
                    // Reduce available inventory
                    product.Quantity--;

                    // Set initial asset information
                    asset.Status = "Available";
                    asset.EmployeeId = null;
                    asset.AssignedDate = null;
                    asset.ReturnDate = null;

                    // Register the asset
                    _context.Assets.Add(asset);

                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    TempData["Success"] =
                        "Asset registered successfully.";

                    return RedirectToAction(nameof(Index));
                }
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "The asset could not be registered because of a database error. Please check the information and try again.");
            }
        }

        // Reload product dropdown if validation fails
        await LoadProducts(asset.ProductId);

        return View(asset);
    }

    // Display the asset assignment form
    public async Task<IActionResult> Assign()
    {
        await LoadAssignmentDropdowns();

        return View();
    }

    // Save the asset assignment
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(AssignAssetViewModel model)
    {
        if (ModelState.IsValid)
        {
            var asset = await _context.Assets
                .FirstOrDefaultAsync(a => a.Id == model.AssetId);

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.Id == model.EmployeeId);

            bool hasActiveAssignment = await _context.AssetAssignments
                .AnyAsync(a =>
                    a.AssetId == model.AssetId &&
                    a.ReturnedDate == null);

            if (asset == null ||
                asset.Status != "Available" ||
                asset.EmployeeId != null ||
                hasActiveAssignment)
            {
                ModelState.AddModelError(
                    nameof(model.AssetId),
                    "This asset is no longer available or already has an active assignment.");
            }
            else if (employee == null || !employee.IsActive)
            {
                ModelState.AddModelError(
                    nameof(model.EmployeeId),
                    "Please select an active employee.");
            }
            else
            {
                asset.EmployeeId = employee.Id;
                asset.Status = "Assigned";
                asset.AssignedDate = DateTime.UtcNow;
                asset.ReturnDate = null;

                var assignment = new AssetAssignment
                {
                    AssetId = asset.Id,
                    EmployeeId = employee.Id,
                    AssignedDate = asset.AssignedDate.Value
                };

                _context.AssetAssignments.Add(assignment);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Asset assigned successfully.";

                return RedirectToAction(nameof(Index));
            }
        }

        // Reload dropdowns if validation fails
        await LoadAssignmentDropdowns(model.AssetId, model.EmployeeId);

        return View(model);
    }

    // Record an asset as lost while assigned to an employee
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkLost(int id)
    {
        var asset = await _context.Assets
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
            return NotFound();

        if (asset.Status != "Assigned" || asset.EmployeeId == null)
        {
            TempData["Error"] =
                "Only currently assigned assets can be marked as lost.";

            return RedirectToAction(nameof(Index));
        }

        var assignment = await _context.AssetAssignments
            .Where(a =>
                a.AssetId == id &&
                a.ReturnedDate == null)
            .OrderByDescending(a => a.AssignedDate)
            .FirstOrDefaultAsync();

        if (assignment == null)
        {
            TempData["Error"] =
                "No active assignment record was found for this asset.";

            return RedirectToAction(nameof(Index));
        }

        assignment.ReturnedDate = DateTime.UtcNow;
        assignment.ResolutionType = "Lost";

        asset.Status = "Lost";
        asset.EmployeeId = null;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Asset marked as lost. Its assignment history has been preserved.";

        return RedirectToAction(nameof(Index));
    }

    // Return an assigned asset
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id)
    {
        var asset = await _context.Assets
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asset == null)
            return NotFound();

        if (asset.Status != "Assigned" || asset.EmployeeId == null)
        {
            TempData["Error"] = "This asset is not currently assigned.";

            return RedirectToAction(nameof(Index));
        }

        var assignment = await _context.AssetAssignments
            .Where(a =>
                a.AssetId == asset.Id &&
                a.ReturnedDate == null)
            .OrderByDescending(a => a.AssignedDate)
            .FirstOrDefaultAsync();

        if (assignment == null)
        {
            TempData["Error"] =
                "The active assignment history record could not be found. The asset was not returned.";

            return RedirectToAction(nameof(Index));
        }

        assignment.ReturnedDate = DateTime.UtcNow;
        assignment.ResolutionType = "Returned";

        asset.EmployeeId = null;
        asset.Status = "Available";
        asset.ReturnDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Asset returned successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Load product dropdown
    private async Task LoadProducts(int? selectedProductId = null)
    {
        ViewBag.Products =
            new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
                await _context.Products
                    .OrderBy(p => p.Name)
                    .ToListAsync(),
                "Id",
                "Name",
                selectedProductId
            );
    }

    // Load asset and employee dropdowns
    private async Task LoadAssignmentDropdowns(
        int? selectedAssetId = null,
        int? selectedEmployeeId = null)
    {
        var availableAssets = await _context.Assets
            .Where(a =>
                a.Status == "Available" &&
                a.EmployeeId == null)
            .Include(a => a.Product)
            .ToListAsync();

        var activeEmployees = await _context.Employees
            .Where(e => e.IsActive)
            .OrderBy(e => e.FullName)
            .ToListAsync();

        ViewBag.Assets =
            new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
                availableAssets.Select(a => new
                {
                    a.Id,
                    DisplayName = a.AssetTag + " - " + a.Product!.Name
                }),
                "Id",
                "DisplayName",
                selectedAssetId
            );

        ViewBag.Employees =
            new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
                activeEmployees,
                "Id",
                "FullName",
                selectedEmployeeId
            );
    }
}
