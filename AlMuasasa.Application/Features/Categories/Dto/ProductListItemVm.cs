using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Categories.Dto
{
    public class ProductListItemVm
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Code { get; set; } = null!;
        public decimal Price { get; set; }
        public decimal StockQuantity { get; set; }
        public string CategoryName { get; set; } = null!;
        public int? CategoryId { get; set; }
        public bool IsActive { get; set; }
    }
}
