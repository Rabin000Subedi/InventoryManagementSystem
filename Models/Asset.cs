
using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public class Asset
{
    public int Id { get; set; }

    [Required]
    [StringLength(30)]
    public string AssetTag { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string SerialNumber { get; set; } = string.Empty;

    [Required]
    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public int? EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    [Required]
    public string Status { get; set; } = "Available";

    public DateTime? AssignedDate { get; set; }

    public DateTime? ReturnDate { get; set; }

    public string? Notes { get; set; }

    // Asset maintenance history
    public ICollection<AssetMaintenance> MaintenanceRecords { get; set; }
        = new List<AssetMaintenance>();

    // Asset retirement record
public AssetRetirement? Retirement { get; set; }    
}
