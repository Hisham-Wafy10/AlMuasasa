using AlMuasasa.Domain.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlMuasasa.Domain.Entities
{
    public class StoreSetting : BaseEntity
    {
        public string StoreName { get; set; }
        public string StorePhone { get; set; }
        public string Address { get; set; }

        public string OwnerName { get; set; }
        public string OwnerPhone { get; set; }

        public string CashierName { get; set; }
        public string EmployeePhone { get; set; }

        public StoreType StoreType { get; set; }
    }
}
