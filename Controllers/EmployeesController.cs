
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;

namespace InventoryManagementSystem.Controllers;

[Authorize]
public class EmployeesController : Controller
{
    private readonly ApplicationDbContext _context;

    public EmployeesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Display employees with search and filters
    public async Task<IActionResult> Index(
        string? searchString,
        string? department,
        string? status)
    {
        var employees = _context.Employees.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            employees = employees.Where(e =>
                e.FullName.Contains(searchString) ||
                e.EmployeeCode.Contains(searchString) ||
                e.Email.Contains(searchString));
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            employees = employees.Where(e =>
                e.Department == department);
        }

        if (status == "Active")
        {
            employees = employees.Where(e => e.IsActive);
        }
        else if (status == "Inactive")
        {
            employees = employees.Where(e => !e.IsActive);
        }

        var employeeList = await employees
            .OrderBy(e => e.FullName)
            .ToListAsync();

        ViewBag.SearchString = searchString;
        ViewBag.SelectedDepartment = department;
        ViewBag.SelectedStatus = status;

        ViewBag.Departments = await _context.Employees
            .Select(e => e.Department)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();

        return View(employeeList);
    }

    // Display employee details and asset assignment history
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var employee = await _context.Employees
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null)
            return NotFound();

        var assetHistory = await _context.AssetAssignments
            .Where(a => a.EmployeeId == id)
            .Include(a => a.Asset)
                .ThenInclude(a => a!.Product)
            .OrderByDescending(a => a.AssignedDate)
            .ToListAsync();

        ViewBag.AssetHistory = assetHistory;

        return View(employee);
    }

    // Display employee creation form
    public IActionResult Create()
    {
        return View();
    }

    // Save a new employee
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Employee employee)
    {
        // Safely normalize input
        employee.EmployeeCode = employee.EmployeeCode?.Trim() ?? string.Empty;
        employee.FullName = employee.FullName?.Trim() ?? string.Empty;
        employee.PhoneNumber = employee.PhoneNumber?.Trim() ?? string.Empty;
        employee.Email = employee.Email?.Trim() ?? string.Empty;
        employee.Department = employee.Department?.Trim() ?? string.Empty;

        // Check for duplicate employee code
        if (!string.IsNullOrWhiteSpace(employee.EmployeeCode))
        {
            bool employeeCodeExists = await _context.Employees
                .AnyAsync(e =>
                    e.EmployeeCode.ToLower() ==
                    employee.EmployeeCode.ToLower());

            if (employeeCodeExists)
            {
                ModelState.AddModelError(
                    nameof(Employee.EmployeeCode),
                    "This employee code is already registered.");
            }
        }

        // Check for duplicate email
        if (!string.IsNullOrWhiteSpace(employee.Email))
        {
            bool emailExists = await _context.Employees
                .AnyAsync(e =>
                    e.Email.ToLower() ==
                    employee.Email.ToLower());

            if (emailExists)
            {
                ModelState.AddModelError(
                    nameof(Employee.Email),
                    "This email address is already registered.");
            }
        }

        if (ModelState.IsValid)
        {
            _context.Employees.Add(employee);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Employee registered successfully.";

            return RedirectToAction(nameof(Index));
        }

        return View(employee);
    }

    // Display employee edit form
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var employee = await _context.Employees.FindAsync(id);

        if (employee == null)
            return NotFound();

        return View(employee);
    }

    // Save employee changes
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Employee employee)
    {
        if (id != employee.Id)
            return NotFound();

        var existingEmployee = await _context.Employees
            .FirstOrDefaultAsync(e => e.Id == id);

        if (existingEmployee == null)
            return NotFound();

        // Safely normalize input
        employee.EmployeeCode = employee.EmployeeCode?.Trim() ?? string.Empty;
        employee.FullName = employee.FullName?.Trim() ?? string.Empty;
        employee.PhoneNumber = employee.PhoneNumber?.Trim() ?? string.Empty;
        employee.Email = employee.Email?.Trim() ?? string.Empty;
        employee.Department = employee.Department?.Trim() ?? string.Empty;

        // Prevent deactivating an employee who currently holds assets
        if (!employee.IsActive)
        {
            bool hasAssignedAssets = await _context.Assets
                .AnyAsync(a => a.EmployeeId == id);

            if (hasAssignedAssets)
            {
                ModelState.AddModelError(
                    nameof(Employee.IsActive),
                    "This employee cannot be deactivated while they have company assets assigned to them. Return all assigned assets first.");
            }
        }

        // Check for duplicate employee code
        if (!string.IsNullOrWhiteSpace(employee.EmployeeCode))
        {
            bool employeeCodeExists = await _context.Employees
                .AnyAsync(e =>
                    e.Id != id &&
                    e.EmployeeCode.ToLower() ==
                    employee.EmployeeCode.ToLower());

            if (employeeCodeExists)
            {
                ModelState.AddModelError(
                    nameof(Employee.EmployeeCode),
                    "This employee code is already registered by another employee.");
            }
        }

        // Check for duplicate email
        if (!string.IsNullOrWhiteSpace(employee.Email))
        {
            bool emailExists = await _context.Employees
                .AnyAsync(e =>
                    e.Id != id &&
                    e.Email.ToLower() ==
                    employee.Email.ToLower());

            if (emailExists)
            {
                ModelState.AddModelError(
                    nameof(Employee.Email),
                    "This email address is already registered by another employee.");
            }
        }

        if (ModelState.IsValid)
        {
            // Update permitted properties only
            existingEmployee.EmployeeCode = employee.EmployeeCode;
            existingEmployee.FullName = employee.FullName;
            existingEmployee.PhoneNumber = employee.PhoneNumber;
            existingEmployee.Email = employee.Email;
            existingEmployee.Department = employee.Department;
            existingEmployee.IsActive = employee.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Employee updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        return View(employee);
    }

    // Display employee delete confirmation
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var employee = await _context.Employees
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null)
            return NotFound();

        return View(employee);
    }

    // Delete employee
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var employee = await _context.Employees.FindAsync(id);

        if (employee == null)
            return NotFound();

        bool hasAssignedAssets = await _context.Assets
            .AnyAsync(a => a.EmployeeId == id);

        bool hasAssignmentHistory = await _context.AssetAssignments
            .AnyAsync(a => a.EmployeeId == id);

        if (hasAssignedAssets || hasAssignmentHistory)
        {
            TempData["Error"] =
                "This employee cannot be deleted because they have current or previous asset assignment records.";

            return RedirectToAction(nameof(Index));
        }

        _context.Employees.Remove(employee);

        await _context.SaveChangesAsync();

        TempData["Success"] = "Employee deleted successfully.";

        return RedirectToAction(nameof(Index));
    }
}
