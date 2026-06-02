using AlMuasasa.Application.Features.Categories;
using AlMuasasa.Application.Features.Customers;
using AlMuasasa.Application.Features.Dashboard;
using AlMuasasa.Application.Features.Invoices;
using AlMuasasa.Application.Features.Invoices.DeleteInvoices;
using AlMuasasa.Application.Features.Invoices.InvoicesIndex;
using AlMuasasa.Application.Features.Invoices.PurchaseInvoice;
using AlMuasasa.Application.Features.Invoices.ReturnInvoice;
using AlMuasasa.Application.Features.Invoices.SalesInvoice.CreateSalesInvoice;
using AlMuasasa.Application.Features.Payments;
using AlMuasasa.Application.Features.Products;
using AlMuasasa.Application.Features.Safe;
using AlMuasasa.Application.Features.SafeShifts;
using AlMuasasa.Application.Features.Settings;
using AlMuasasa.Application.Features.Suppliers;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace AlMuasasa.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<ISalesInvoiceService, SalesInvoiceService>();
            services.AddScoped<IPurchaseInvoiceService, PurchaseInvoiceService>();
            services.AddScoped<IReturnInvoiceService, ReturnInvoiceService>();
            services.AddScoped<IInvoiceFinalizeService, InvoiceFinalizeService>();
            services.AddScoped<IInvoiceSearchService, InvoiceSearchService>();
            services.AddScoped<IInvoiceDeleteService, InvoiceDeleteService>();

            services.AddScoped<ICustomerService, CustomerService>();
            services.AddScoped<ISupplierService, SupplierService>();
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<ISafeService, SafeService>();
            services.AddScoped<ISafeShiftService, SafeShiftService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IStoreSettingService, StoreSettingService>();

            services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

            return services;
        }
    }
}
