using AlMuasasa.Application.Common.Interfaces;
using AlMuasasa.Domain.Common;
using Microsoft.EntityFrameworkCore;


namespace AlMuasasa.Application.Features.Dashboard
{
    public class DashboardService : IDashboardService
    {
        private readonly IApplicationDbContext _context;

        public DashboardService(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
        {
            var result = new DashboardDto();

            var pendingSales = await _context.Invoices
                .Where(i => i.IsActive
                         && i.Status == InvoiceStatus.Finalized
                         && i.PaymentType == PaymentType.Credit
                         && i.Type == InvoiceType.Sales
                         && i.IsPendingPayment)
                .Select(i => new PendingCreditInvoiceDto
                {
                    InvoiceId = i.Id,
                    TotalAmount = i.TotalAmount,
                    PaidAmount = i.Payments.Sum(p => p.Amount),
                    RemainingAmount = i.TotalAmount - i.Payments.Sum(p => p.Amount),
                    InvoiceDate = i.InvoiceDate,
                    InvoiceType = i.Type,
                    PaymentType = i.PaymentType,
                    ContactName = i.Customer != null ? i.Customer.Name : "غير محدد",
                    ContactPhone = i.Customer != null ? i.Customer.PhoneNumber : null
                })
                .OrderByDescending(dto => dto.InvoiceDate)
                .ToListAsync(cancellationToken);

            var pendingPurchases = await _context.Invoices
                .Where(i => i.IsActive
                         && i.Status == InvoiceStatus.Finalized
                         && i.PaymentType == PaymentType.Credit
                         && i.Type == InvoiceType.Purchase
                         && i.IsPendingPayment)
                .Select(i => new PendingCreditInvoiceDto
                {
                    InvoiceId = i.Id,
                    TotalAmount = i.TotalAmount,
                    PaidAmount = i.Payments.Sum(p => p.Amount),
                    RemainingAmount = i.TotalAmount - i.Payments.Sum(p => p.Amount),
                    InvoiceDate = i.InvoiceDate,
                    InvoiceType = i.Type,
                    PaymentType = i.PaymentType,
                    ContactName = i.Supplier != null ? (i.Supplier.Name ?? i.Supplier.CompanyName) : "غير محدد",
                    ContactPhone = i.Supplier != null ? i.Supplier.PhoneNumber : null
                })
                .OrderByDescending(dto => dto.InvoiceDate)
                .ToListAsync(cancellationToken);

            result.PendingSalesInvoices = pendingSales;
            result.PendingPurchaseInvoices = pendingPurchases;

            var lowStockProducts = await _context.Products
                .Where(p => p.IsActive && p.StockQuantity <= p.MinStockLevel)
                .OrderBy(p => p.StockQuantity - p.MinStockLevel)
                .Take(10)
                .Select(p => new LowStockProductDto
                {
                    ProductId = p.Id,
                    ProductName = p.Name,
                    CurrentStock = p.StockQuantity,
                    MinStockLevel = p.MinStockLevel
                })
                .ToListAsync(cancellationToken);

            result.LowStockProducts = lowStockProducts;

            return result;
        }
    }
}
