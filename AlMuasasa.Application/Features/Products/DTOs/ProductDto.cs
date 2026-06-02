using System;

namespace AlMuasasa.Application.Features.Products.DTOs
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }

        public decimal StandardListPrice { get; set; }
        public decimal PurchaseDiscountPercent { get; set; }
        public decimal SalesDiscountPercent { get; set; }
        public decimal NetCost { get; set; }

        public decimal StockQuantity { get; set; }
        public decimal MinStockLevel { get; set; }
        public string? Unit { get; set; }
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public bool IsActive { get; set; } = true;
    }
}