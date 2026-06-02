using System;
using System.Collections.Generic;

namespace AlMuasasa.Web.Models.Categories
{
    public class CategoryTreeViewModel
    {
        public int Id { get; set; }
        public string Text { get; set; } = null!;
        public string? Path { get; set; }
        public int Level { get; set; }
        public bool HasChildren { get; set; }
        public string? Icon { get; set; }

        // لـ jsTree
        public object? State { get; set; }
        public IEnumerable<CategoryTreeViewModel>? Children { get; set; }
        public Dictionary<string, string>? LiAttributes { get; set; }
        public Dictionary<string, string>? AAttributes { get; set; }
    }
}