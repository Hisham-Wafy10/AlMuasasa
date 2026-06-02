using System;

namespace AlMuasasa.Application.Features.Products.DTOs
{
    public class ProductItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal SalePrice { get; set; }
        public decimal StockQuantity { get; set; }
        public string? Unit { get; set; }
        public string? CategoryName { get; set; }
        public bool IsAvailable => StockQuantity > 0;
    }
}