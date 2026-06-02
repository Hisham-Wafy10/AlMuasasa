using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Common
{
   
        public class PaginatedResult<T>
        {
            public List<T> Items { get; set; } = new();
            public int PageNumber { get; set; }
            public int TotalPages { get; set; }
            public int TotalCount { get; set; }
            public bool HasPreviousPage => PageNumber > 1;
            public bool HasNextPage => PageNumber < TotalPages;

            public PaginatedResult() { }

            public PaginatedResult(List<T> items, int count, int pageNumber, int pageSize)
            {
                Items = items;
                PageNumber = pageNumber;
                TotalPages = (int)Math.Ceiling(count / (double)pageSize);
                TotalCount = count;
            }

            // ميثود مساعدة عشان نكريت النتيجة بسهولة من أي Queryable
            public static async Task<PaginatedResult<T>> CreateAsync(IQueryable<T> source, int pageNumber, int pageSize)
            {
                var count = await source.CountAsync();
                var items = await source.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
                return new PaginatedResult<T>(items, count, pageNumber, pageSize);
            }
        }
    }

