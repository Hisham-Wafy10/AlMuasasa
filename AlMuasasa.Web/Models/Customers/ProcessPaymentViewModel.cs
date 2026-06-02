using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace AlMuasasa.Web.Models.Customers
{
    public class ProcessPaymentViewModel
    {
        public int CustomerId { get; set; }
        [Required (ErrorMessage = "ÌÃ» «Œ Ì«— «·›« Ê—… «·„—«œ ”œ«œÂ« !")]
        public int InvoiceId { get; set; }
        public decimal Amount { get; set; }
        public string? Notes { get; set; }
        public List<SelectListItem>? AvailableInvoices { get; set; }
    }
}