
using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public class AssetRetirement
{
    public int Id { get; set; }

    [Required]
    public int AssetId { get; set; }

    public Asset? Asset { get; set; }

    [Required]
    [StringLength(500)]
    public string RetirementReason { get; set; } = string.Empty;

    [Required]
    public string DisposalMethod { get; set; } = string.Empty;

    [Required]
    public DateTime RetirementDate { get; set; } = DateTime.UtcNow;

    [Required]
    [StringLength(100)]
    public string AuthorizedBy { get; set; } = string.Empty;

    public string? AdditionalNotes { get; set; }
}
