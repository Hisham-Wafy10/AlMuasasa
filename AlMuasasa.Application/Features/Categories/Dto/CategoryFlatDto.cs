using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Categories.Dto
{
    public class CategoryFlatDto
    {
        public string Id { get; set; } = null!;
        public string Text { get; set; } = null!; 
        public int Level { get; set; }
        public bool HasChildren { get; set; }
    }
}
