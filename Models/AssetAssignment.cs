
using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public class AssetAssignment
{
    public int Id { get; set; }

    [Required]
    public int AssetId { get; set; }

    public Asset? Asset { get; set; }

    [Required]
    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;

    public DateTime? ReturnedDate { get; set; }

    // Records how the assignment was resolved
    [Required]
    public string ResolutionType { get; set; } = "Returned";
}
