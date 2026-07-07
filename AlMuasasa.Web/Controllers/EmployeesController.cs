using Microsoft.AspNetCore.Mvc;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Application.Features.Employees;

namespace AlMuasasa.Web.Controllers
{ 
    public class EmployeesController : Controller
    {
        private readonly IEmployeeService _employeeService;

        // حقن الخدمة بدلاً من الـ DbContext
        public EmployeesController(IEmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        public async Task<IActionResult> Index()
        {
            var employees = await _employeeService.GetAllEmployeesAsync();
            return View(employees);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Employee emp)
        {
            if (ModelState.IsValid)
            {
                await _employeeService.CreateEmployeeAsync(emp);
                return RedirectToAction(nameof(Index));
            }
            return View(emp);
        }
        public async Task<IActionResult> ArchivedPeriods(int id)
        {
            var employee = await _employeeService.GetEmployeeByIdAsync(id);
            if (employee == null) return NotFound();

            ViewBag.EmployeeId = id;
            ViewBag.EmployeeName = employee.Name;

            // جلب سجلات الـ Payroll التاريخية مباشرة
            var archivedPayrolls = await _employeeService.GetPayrollHistoryAsync(id);

            return View(archivedPayrolls);
        }
        // 3. أكشن تسجيل الحضور اليومي السريع (تستقبل طلب الـ AJAX وتعود بـ استجابة نجاح HTTP 200)
        [HttpPost]
        public async Task<IActionResult> RegisterAttendance(int id, AttendanceStatus status, decimal bonus, decimal deduction, decimal advance)
        {
            try
            {
                await _employeeService.RegisterAttendanceAsync(id, status, bonus, deduction, advance);
                return Ok(); // تعود بـ 200 OK ليتعامل معها جافاسكريبت فورا ويقوم بزيادة الكروت
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = "حدث خطأ أثناء الحفظ" });
            }
        }

        public async Task<IActionResult> History(int id)
        {
            var records = await _employeeService.GetAttendanceHistoryAsync(id);

            // للحفاظ على الواجهة القديمة
            var emp = await _employeeService.GetEmployeeByIdAsync(id);
            ViewBag.EmployeeName = emp?.Name;
            ViewBag.EmployeeId = id;

            return View(records);
        }

        [HttpPost]
        public async Task<IActionResult> SettleAccount(int employeeId, string periodName)
        {
            var result = await _employeeService.SettleAccountAsync(employeeId, periodName);

            if (result == null)
            {
                // إما الموظف غير موجود أو لا توجد سجلات حضور مفتوحة لتصفيتها
                TempData["Error"] = "لا توجد حركات مفتوحة لتصفيتها حالياً.";
                return RedirectToAction(nameof(History), new { id = employeeId });
            }

            TempData["Success"] = $"تمت تصفية الحساب بنجاح للفترة {periodName}";

            // التوجيه التلقائي لصفحة الأرشيف لرؤية الفترات المغلقة فوراً
            return RedirectToAction(nameof(ArchivedPeriods), new { id = employeeId });
        }
        [HttpPost]
        public async Task<IActionResult> Edit(int id, string name, string phoneNumber, EmployeeType employeeType, decimal? dailyWage, decimal? monthlySalary)
        {
            await _employeeService.UpdateEmployeeAsync(id, name, phoneNumber, employeeType, dailyWage, monthlySalary);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            await _employeeService.DeleteEmployeeAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}