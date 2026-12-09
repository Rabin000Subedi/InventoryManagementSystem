
using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.ViewModels;

public class AssignAssetViewModel
{
    [Required(ErrorMessage = "Please select an asset.")]
    public int AssetId { get; set; }

    [Required(ErrorMessage = "Please select an employee.")]
    public int EmployeeId { get; set; }
}
