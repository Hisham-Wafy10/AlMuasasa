using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Categories.Dto
{
    /// <summary>
    /// Result DTO for category search (Select2 format)
    /// RECOMMENDATION: Move this to AlMuasasa.Application/Features/Categories/DTOs/CategorySearchResult.cs
    /// </summary>
    public class CategorySearchResult
    {
        public string id { get; set; } = null!;
        public string text { get; set; } = null!;
        public string? path { get; set; }
        public int level { get; set; }
    }
}
