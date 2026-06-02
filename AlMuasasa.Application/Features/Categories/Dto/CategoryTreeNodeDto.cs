using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Categories.Dto
{
    /// <summary>
    /// jsTree-compatible node DTO.
    /// jsTree expects: id, text, children (bool or array), icon, state
    /// </summary>
    public class CategoryTreeNodeDto
    {
        public string Id { get; set; } = null!;
        public string Text { get; set; } = null!;
        public string? Icon { get; set; }
        public bool Children { get; set; }   // true = has children (lazy load)
        public CategoryNodeState State { get; set; } = new();
        public CategoryNodeData Data { get; set; } = new();
    }

    public class CategoryNodeState
    {
        public bool Opened { get; set; } = false;
        public bool Selected { get; set; } = false;
    }

    public class CategoryNodeData
    {
        public int Level { get; set; }
        public string Path { get; set; } = null!;
        public bool HasProducts { get; set; }

    }
}
