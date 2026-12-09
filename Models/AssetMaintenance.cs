
using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public class AssetMaintenance
{
    public int Id { get; set; }

    [Required]
    public int AssetId { get; set; }

    public Asset? Asset { get; set; }

    [Required]
    [StringLength(500)]
    public string MaintenanceReason { get; set; } = string.Empty;

    [Required]
    public DateTime MaintenanceDate { get; set; } = DateTime.UtcNow;

    public DateTime? CompletionDate { get; set; }

    public string? RepairNotes { get; set; }

    [Required]
    public string Status { get; set; } = "In Progress";
}
