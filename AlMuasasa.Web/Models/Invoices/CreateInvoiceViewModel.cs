// AlMuasasa.Application.Features.SalesInvoices.ViewModels/CreateInvoiceViewModel.cs
using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlMuasasa.Application.Features.SalesInvoices.ViewModels
{
    public class CreateInvoiceViewModel
    {
        public CreateInvoiceViewModel()
        {
            Items = new List<InvoiceItemDto>();
            Customers = new List<Customer>();
            Products = new List<Product>();
        }


        public int ProductId { get; set; }

        public int Quantity { get; set; }

        // السعر الذي سيُباع به (غالباً يبدأ بسعر اللستة)
        public decimal UnitPrice { get; set; }

        // الخصم الذي سيحصل عليه الزبون (مثلاً 10%)
        public decimal CustomerDiscountPercentage { get; set; }
        [Required]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "العميل مطلوب")]
        public int CustomerId { get; set; }
        public List<Customer> Customers { get; set; }

        [Required(ErrorMessage = "حالة الفاتورة مطلوبة")]
        public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

        public List<InvoiceItemDto> Items { get; set; }
        public List<Product> Products { get; set; }

        public decimal TotalAmount { get; set; }
    }

   
}