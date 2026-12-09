
using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models;

public class Product
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 100000000)]
    public decimal Price { get; set; }

    [Range(0, 100000)]
    public int Quantity { get; set; }

    [Range(0, 100000)]
    public int LowStockThreshold { get; set; } = 5;

    [Required]
    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    public ICollection<StockTransaction> StockTransactions { get; set; }
    = new List<StockTransaction>();

   
}
