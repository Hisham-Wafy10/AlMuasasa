using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AlMuasasa.Infrastructure.Data;
using AlMuasasa.Domain.Entities;



namespace AlMuasasa.Web.Controllers 
{
    public class EmployeesController : Controller
    {
        private readonly ApplicationDbContext _context;
        public EmployeesController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index() => View(await _context.Employees.ToListAsync());

        // 2. حفظ موظف جديد
        [HttpPost]
        public async Task<IActionResult> Create(Employee emp)
        {
            if (ModelState.IsValid)
            {
                _context.Employees.Add(emp);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // 3. تسجيل حضور الموظف (إضافة يومية + حوافز + سلف)
        [HttpPost]
        public async Task<IActionResult> RegisterAttendance(int id, decimal bonus, decimal advance)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return NotFound();

            var record = new AttendanceRecord
            {
                EmployeeId = id,
                Date = DateTime.Now,
                WagePaid = emp.DailyWage,    // يسحب اليومية الثابتة من ملف الموظف
                Bonus = bonus,               // الحوافز المدخلة من المودال
                AdvancePayment = advance      // السلف المدخلة من المودال (العمود الجديد)
            };

            _context.AttendanceRecords.Add(record);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // 4. سجل حضور الموظف (صفحة التفاصيل)
        public async Task<IActionResult> History(int id)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return NotFound();

            var records = await _context.AttendanceRecords
                .Where(r => r.EmployeeId == id)
                .OrderByDescending(r => r.Date)
                .ToListAsync();

            ViewBag.EmployeeName = emp.Name;
            ViewBag.EmployeeId = id; // مهم جداً لزرار التصفية في الـ View

            return View(records);
        }

        // 5. تصفية الحساب (مسح جميع السجلات نهائياً)
        [HttpPost]
        public async Task<IActionResult> SettleAccount(int employeeId)
        {
            // جلب كل سجلات الموظف المعين
            var records = await _context.AttendanceRecords
                .Where(r => r.EmployeeId == employeeId)
                .ToListAsync();

            if (records.Any())
            {
                // مسح السجلات من قاعدة البيانات
                _context.AttendanceRecords.RemoveRange(records);
                await _context.SaveChangesAsync();
            }

            // إعادة التوجيه لصفحة السجل (ستظهر فارغة الآن)
            return RedirectToAction(nameof(History), new { id = employeeId });
        }

        // 6. تعديل بيانات الموظف
        [HttpPost]
        public async Task<IActionResult> Edit(int id, string name, string phoneNumber, decimal dailyWage)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return NotFound();

            emp.Name = name;
            emp.PhoneNumber = phoneNumber;
            emp.DailyWage = dailyWage;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // 7. حذف الموظف
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return NotFound();

            // حذف سجلات الحضور المرتبطة
            var records = await _context.AttendanceRecords
                .Where(r => r.EmployeeId == id)
                .ToListAsync();
            if (records.Any())
                _context.AttendanceRecords.RemoveRange(records);

            _context.Employees.Remove(emp);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}