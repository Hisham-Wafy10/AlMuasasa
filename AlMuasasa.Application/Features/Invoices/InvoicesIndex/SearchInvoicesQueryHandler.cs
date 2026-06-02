using AlMuasasa.Application.Common.Interfaces;
using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Common;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;


namespace AlMuasasa.Application.Features.Invoices.InvoicesIndex
{
        public interface IInvoiceSearchService
        {
            Task<List<InvoiceListItemDto>> SearchAsync(SearchInvoicesDto request, CancellationToken cancellationToken = default);
        }

        public class InvoiceSearchService : IInvoiceSearchService
        {
            private readonly IApplicationDbContext _context;

            public InvoiceSearchService(IApplicationDbContext context)
            {
                _context = context;
            }

            public async Task<List<InvoiceListItemDto>> SearchAsync(SearchInvoicesDto request, CancellationToken cancellationToken)
            {
                var query = _context.Invoices
                    .AsNoTracking()
                    .Where(i => i.IsActive == true);

                if (!string.IsNullOrWhiteSpace(request.SearchTerm))
                {
                    var term = request.SearchTerm.Trim();
                    var termLower = term.ToLower();
                    bool isNumeric = long.TryParse(term, out long searchNumber);

                    query = query.Where(i =>
                        (isNumeric && i.Id == searchNumber) ||

                        (i.Customer != null && (
                            i.Customer.Name.ToLower().Contains(termLower) ||
                            (i.Customer.PhoneNumber != null && i.Customer.PhoneNumber.Contains(term))
                        )) ||

                        (i.Supplier != null && (
                            i.Supplier.Name.ToLower().Contains(termLower) ||
                            (i.Supplier.PhoneNumber != null && i.Supplier.PhoneNumber.Contains(term))
                        ))
                    );
                }

                return await query
                    .OrderByDescending(i => i.InvoiceDate)
                    .Take(50)
                    .Select(i => new InvoiceListItemDto
                    {
                        Id = i.Id,
                        TotalAmount = i.TotalAmount,
                        Status = i.Status,
                        InvoiceType = i.Type,

                        CustomerName = i.Type == InvoiceType.Purchase
                            ? i.Supplier != null ? i.Supplier.Name : null
                            : i.Type == InvoiceType.Return && i.ParentInvoice != null
                                ? (i.ParentInvoice.Type == InvoiceType.Purchase
                                    ? i.ParentInvoice.Supplier != null ? i.ParentInvoice.Supplier.Name : null
                                    : i.ParentInvoice.Customer != null ? i.ParentInvoice.Customer.Name : null)
                                : i.Customer != null ? i.Customer.Name : null,

                        CustomerPhone = i.Type == InvoiceType.Purchase
                            ? i.Supplier != null ? i.Supplier.PhoneNumber : null
                            : i.Type == InvoiceType.Return && i.ParentInvoice != null
                                ? (i.ParentInvoice.Type == InvoiceType.Purchase
                                    ? i.ParentInvoice.Supplier != null ? i.ParentInvoice.Supplier.PhoneNumber : null
                                    : i.ParentInvoice.Customer != null ? i.ParentInvoice.Customer.PhoneNumber : null)
                                : i.Customer != null ? i.Customer.PhoneNumber : null
                    })
                    .ToListAsync(cancellationToken);
            }
        }
    }
