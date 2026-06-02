using AlMuasasa.Web.Models.Invoices;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AlMuasasa.Web.ViewModels.Invoices
{
    public class InvoiceStep1ViewModel
    {
        public List<InvoiceItemViewModel> Items { get; set; } = new();

        [Display(Name = "إجمالي البنود")]
        public int ItemsCount => Items.Count;

        [Display(Name = "المجموع الجزئي")]
        [DataType(DataType.Currency)]
        public decimal SubTotal => Items.Sum(i => i.LineTotal);

        // مؤقت لتخزين بيانات الخطوة التالية
        [ScaffoldColumn(false)]
        public string? TempCustomerPhone { get; set; }
    }


   
}