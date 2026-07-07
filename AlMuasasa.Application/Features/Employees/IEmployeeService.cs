using AlMuasasa.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Employees
{
    public interface IEmployeeService
    {

        Task<IEnumerable<Employee>> GetAllEmployeesAsync();
        Task<Employee?> GetEmployeeByIdAsync(int id);
        Task CreateEmployeeAsync(Employee employee);
        Task UpdateEmployeeAsync(int id, string name, string phoneNumber, EmployeeType type, decimal? dailyWage, decimal? monthlySalary);
        Task DeleteEmployeeAsync(int id);

        // دوال الحضور والتصفية الجديدة
        Task RegisterAttendanceAsync(int employeeId, AttendanceStatus status, decimal bonus, decimal deduction, decimal advance);
        Task<IEnumerable<AttendanceRecord>> GetAttendanceHistoryAsync(int employeeId);
        Task<PayrollRecord?> SettleAccountAsync(int employeeId, string periodName);

        Task<IEnumerable<PayrollRecord>> GetPayrollHistoryAsync(int employeeId);

    }
}
