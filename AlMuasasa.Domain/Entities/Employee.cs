using AlMuasasa.Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace AlMuasasa.Domain.Entities
{
    /// <summary>
    /// Employee entity for managing staff
    /// </summary>
    public class Employee
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم الموظف مطلوب")]
        public string Name { get; set; }

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        public string PhoneNumber { get; set; }

        [Required(ErrorMessage = "قيمة اليومية مطلوبة")]
        public decimal DailyWage { get; set; } // الأجر اليومي الثابت (مثلاً 200)

        // علاقة مع سجلات الحضور
        public List<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    }
    public class AttendanceRecord
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        public Employee Employee { get; set; }

        public DateTime Date { get; set; } // تاريخ اليوم

        public decimal WagePaid { get; set; } // اليومية اللي استلمها (بناخدها من DailyWage)

        public decimal Bonus { get; set; }    // الحوافز (تلقائياً تبدأ بـ 0)

        public decimal AdvancePayment { get; set; }

        // الإجمالي الجديد: (اليومية + الحوافز) - السلفة
        public decimal TotalReceived => WagePaid + Bonus - AdvancePayment;
    }
}
