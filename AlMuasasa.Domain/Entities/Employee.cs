using System.ComponentModel.DataAnnotations;

namespace AlMuasasa.Domain.Entities
{
   
        public enum EmployeeType
        {
            Daily = 1,
            Monthly = 2
        }

        public enum AttendanceStatus
        {
            Present = 1,      // حاضر
            Absent = 2,       // غائب
            OfficialLeave = 3 // إجازة رسمية/مسموح بها
        }

    /// <summary>
    /// Employee entity for managing staff
    /// </summary>
    /// 
    public class Employee
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم الموظف مطلوب")]
        public string Name { get; set; } = null!;

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        public string PhoneNumber { get; set; } = null!;

        public EmployeeType EmployeeType { get; set; }

        public decimal? DailyWage { get; set; }
        public decimal? MonthlySalary { get; set; }
        public decimal? MinAttendanceDays { get; set; }

        public decimal DailyWageFromSalary => MonthlySalary.HasValue ? MonthlySalary.Value / 30 : 0;

        // إضافة: رصيد الإجازات المسموح بها شهرياً (الافتراضي 4)
        public int AllowedLeaveDays { get; set; } = 4;

        public List<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();

        // إضافة: علاقة مع سجلات الرواتب المقفلة
        public List<PayrollRecord> PayrollRecords { get; set; } = new List<PayrollRecord>();
    }
    public class AttendanceRecord
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public DateTime Date { get; set; } 

        public AttendanceStatus Status { get; set; } // حاضر، غائب، إجازة
       public bool IsSettled { get; set; } = false;
        public decimal Bonus { get; set; }           // حوافز اليوم
        public decimal Deduction { get; set; }       // خصم مباشر (غير مرتبط بالغياب، مثلاً كسر شيء)
        public decimal AdvancePayment { get; set; }  // السلف التي سحبها في هذا اليوم

    }

    public class PayrollRecord
    {
        public int Id { get; set; }

        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public DateTime StartDate { get; set; } // تاريخ بداية المدة 
        public DateTime EndDate { get; set; }   // تاريخ نهاية المدة (تاريخ التصفير)

        // اسم المدة (مثال: "يوليو 2026")
        public string PeriodName { get; set; } = string.Empty;

        // السجل التاريخي للراتب وقتها (حتى لو زاد راتبه لاحقاً، هذا السجل يحتفظ بالرقم القديم)
        public decimal BaseSalaryOrWageSnapshot { get; set; }

        // إحصائيات الأيام
        public int WorkedDays { get; set; }   // أيام الحضور الفعلية
        public int AbsentDays { get; set; }   // أيام الغياب الكلية
        public int DeductedDays { get; set; } // أيام الغياب التي سيتم الخصم عليها (بعد طرح الإجازات المسموحة)
        public decimal DailyRate { get; set; }                    // اليومية المحسوبة
        public decimal? MinAttendanceDaysSnapshot { get; set; }       // الحد الأدنى وقت التصفية
        // الماليات المجمدة
        public decimal TotalBonuses { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal TotalAdvances { get; set; }

        // الصافي النهائي بناءً على معادلاتك
        public decimal NetSalary { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now; // وقت إجراء التصفية
    }


}
