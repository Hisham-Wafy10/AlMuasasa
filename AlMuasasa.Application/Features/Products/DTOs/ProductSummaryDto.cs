using System;

namespace AlMuasasa.Application.Features.Products.DTOs
{
    public class ProductSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public decimal SalePrice { get; set; }
        public decimal StockQuantity { get; set; }
        public string? Unit { get; set; }
        public string? CategoryName { get; set; }
        public string? CategoryPath { get; set; }
        public bool IsAvailable => StockQuantity > 0;
    }
}