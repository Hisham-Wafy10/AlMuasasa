using System;
using System.Collections.Generic;

namespace AlMuasasa.Web.Models.Customers
{
    public class AccountStatementViewModel
    {
        public int CustomerId { get; set; }
        public int? ClearanceId { get; set; }
        public string CustomerName { get; set; } = null!;
        public decimal CurrentBalance { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public decimal OpeningBalance { get; set; }
        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal ClosingBalance { get; set; }
        public List<AccountStatementLineItem> Lines { get; set; } = new();
    }

    public class AccountStatementLineItem
    {
        public DateTime Date { get; set; }
        public string Type { get; set; } = null!;
        public long? ReferenceId { get; set; }
        public string Description { get; set; } = null!;
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal RunningBalance { get; set; }
        public string? Notes { get; set; }
    }
}
