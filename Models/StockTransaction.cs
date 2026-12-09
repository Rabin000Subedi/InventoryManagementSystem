
using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public class StockTransaction
{
    public int Id { get; set; }

    [Required]
    public int ProductId { get; set; }

    public Product? Product { get; set; }

    [Required]
    [Range(1, 100000)]
    public int Quantity { get; set; }

    [Required]
    public string MovementType { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
