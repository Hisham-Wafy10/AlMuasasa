using AlMuasasa.Application.Common.Interfaces;
using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlMuasasa.Application.Features.Employees
{
    public class EmployeeService : IEmployeeService
    {
        private readonly IApplicationDbContext _context;

        public EmployeeService(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Employee>> GetAllEmployeesAsync() =>
            await _context.Employees.ToListAsync();

        public async Task<Employee?> GetEmployeeByIdAsync(int id) =>
            await _context.Employees.FindAsync(id);

        public async Task CreateEmployeeAsync(Employee emp)
        {
            // تنظيف القيم بناءً على نوع الموظف
            if (emp.EmployeeType == EmployeeType.Daily)
                emp.MonthlySalary = null;
            else
                emp.DailyWage = null;

            _context.Employees.Add(emp);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateEmployeeAsync(int id, string name, string phoneNumber, EmployeeType type, decimal? dailyWage, decimal? monthlySalary)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return;

            emp.Name = name;
            emp.PhoneNumber = phoneNumber;
            emp.EmployeeType = type;

            if (type == EmployeeType.Daily)
            {
                emp.DailyWage = dailyWage;
                emp.MonthlySalary = null;
            }
            else
            {
                emp.MonthlySalary = monthlySalary;
                emp.DailyWage = null;
            }

            await _context.SaveChangesAsync();
        }

        public async Task DeleteEmployeeAsync(int id)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return;

            // لا نمسح الحضور لأننا نحتاجه في السجل المالي، يمكنك تركه أو عمل Soft Delete
            _context.Employees.Remove(emp);
            await _context.SaveChangesAsync();
        }

        public async Task RegisterAttendanceAsync(int employeeId, AttendanceStatus status, decimal bonus, decimal deduction, decimal advance)
        {
            var today = DateTime.Now.Date;

            bool alreadyExists = await _context.AttendanceRecords.
                AnyAsync(a => a.EmployeeId == employeeId && a.Date == today);

            if (alreadyExists)
            {
                throw new InvalidOperationException("تم تسجيل حضور هذا الموظف بالفعل في هذا اليوم.");
            }


            var record = new AttendanceRecord
            {
                EmployeeId = employeeId,
                Date = DateTime.Now.Date, // تسجيل التاريخ الحالي بدون وقت
                Status = status,
                Bonus = bonus,
                Deduction = deduction,
                AdvancePayment = advance,
                IsSettled = false // دائمًا تنزل في الفترة المفتوحة قيد الانتظار
            };

            

            _context.AttendanceRecords.Add(record);
            await _context.SaveChangesAsync();
        }

        // 2. جلب سجلات الحضور الحالية (التي لم تُصفى بعد) لصفحة History
        public async Task<IEnumerable<AttendanceRecord>> GetAttendanceHistoryAsync(int employeeId)
        {
            return await _context.AttendanceRecords
                .Where(r => r.EmployeeId == employeeId && !r.IsSettled)
                .OrderByDescending(r => r.Date)
                .ToListAsync();
        }

        // 3. جلب أرشيف الفترات المغلقة مباشرة من جدول الـ Payroll لصفحة ArchivedPeriods
        public async Task<IEnumerable<PayrollRecord>> GetPayrollHistoryAsync(int employeeId)
        {
            return await _context.PayrollRecords
                .Where(p => p.EmployeeId == employeeId)
                .OrderByDescending(p => p.EndDate)
                .ToListAsync();
        }

        // 4. إجراء عملية التصفية وإغلاق الفترة الحالية
        public async Task<PayrollRecord?> SettleAccountAsync(int employeeId, string periodName)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return null;

            // جلب الأيام المفتوحة الحالية فقط
            var currentRecords = await _context.AttendanceRecords
                .Where(r => r.EmployeeId == employeeId && !r.IsSettled)
                .ToListAsync();

            if (!currentRecords.Any()) return null;

            // الحسابات التجميعية
            int workedDays = currentRecords.Count(r => r.Status == AttendanceStatus.Present);
            int absentDays = currentRecords.Count(r => r.Status == AttendanceStatus.Absent);
            decimal totalBonuses = currentRecords.Sum(r => r.Bonus);
            decimal totalDeductions = currentRecords.Sum(r => r.Deduction);
            decimal totalAdvances = currentRecords.Sum(r => r.AdvancePayment);

            decimal baseSalarySnapshot = 0;
            decimal netSalary = 0;
            decimal dailyRate = 0;

            if (employee.EmployeeType == EmployeeType.Daily)
            {
                // ==================== الموظف اليومي ====================
                baseSalarySnapshot = employee.DailyWage ?? 0;
                netSalary = (workedDays * baseSalarySnapshot) + totalBonuses - totalDeductions - totalAdvances;
                dailyRate = baseSalarySnapshot;
            }
            else // ==================== الموظف الشهري ====================
            {
                baseSalarySnapshot = employee.MonthlySalary ?? 0;
                dailyRate = baseSalarySnapshot / 30m;   // DailyWageFromSalary

                decimal minAttendance = employee.MinAttendanceDays ?? 0; // لو null يُعتبر 0

                if (workedDays >= minAttendance)
                {
                    // ✅ حضر الحد الأدنى أو أكثر → يستحق الراتب كامل
                    netSalary = baseSalarySnapshot + totalBonuses - totalDeductions - totalAdvances;
                }
                else
                {
                    // ❌ حضر أقل من الحد الأدنى → يحسب باليومية
                    netSalary = (workedDays * dailyRate) + totalBonuses - totalDeductions - totalAdvances;
                }
            }

            // إنشاء سجل التصفية
            var payroll = new PayrollRecord
            {
                EmployeeId = employeeId,
                StartDate = currentRecords.Min(r => r.Date),
                EndDate = currentRecords.Max(r => r.Date),
                PeriodName = periodName,
                BaseSalaryOrWageSnapshot = baseSalarySnapshot,
                WorkedDays = workedDays,
                AbsentDays = absentDays,
                DeductedDays = employee.EmployeeType == EmployeeType.Monthly && workedDays < (employee.MinAttendanceDays ?? 0)
                                ? absentDays
                                : 0,

                DailyRate = dailyRate,                    // إضافة مفيدة للأرشيف
                MinAttendanceDaysSnapshot = employee.MinAttendanceDays, // حفظ الحد الأدنى وقت التصفية

                TotalBonuses = totalBonuses,
                TotalDeductions = totalDeductions,
                TotalAdvances = totalAdvances,
                NetSalary = netSalary,
                CreatedAt = DateTime.Now
            };

            // حفظ السجل وتحديث الحركات
            _context.PayrollRecords.Add(payroll);

            foreach (var record in currentRecords)
            {
                record.IsSettled = true;
            }

            await _context.SaveChangesAsync();

            return payroll;
        }


    }



}

