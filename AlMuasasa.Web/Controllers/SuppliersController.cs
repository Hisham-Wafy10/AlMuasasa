using AlMuasasa.Application.Features.Suppliers;
using AlMuasasa.Application.Features.Suppliers.DTOs;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Infrastructure.Data;
using AlMuasasa.Web.Models.Suppliers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AlMuasasa.Web.Controllers
{
    public class SuppliersController : BaseController
    {
        private readonly ISupplierService _supplierService;
        private readonly ApplicationDbContext _db;

        public SuppliersController(ISupplierService supplierService, ApplicationDbContext db)
        {
            _supplierService = supplierService;
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var suppliers = await _supplierService.GetAllAsync();
            return View(suppliers);
        }

        public IActionResult Create()
        {
            return View(new SupplierFormViewModel
            {
                Name = string.Empty,
                CompanyName = null,
                PhoneNumber = null,
                Email = null,
                Address = null,
                Notes = null
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SupplierFormViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);
            await _supplierService.CreateAsync(
                name: vm.Name,
                companyName: vm.CompanyName,
                phoneNumber: vm.PhoneNumber,
                email: vm.Email,
                address: vm.Address,
                notes: vm.Notes,
                openingBalance: vm.OpeningBalance
            );
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var supplier = await _supplierService.GetByIdAsync(id);
            return View(supplier);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var supplier = await _supplierService.GetByIdAsync(id);
            return View(new SupplierFormViewModel
            {
                Id = supplier.Id,
                Name = supplier.Name,
                CompanyName = supplier.CompanyName,
                PhoneNumber = supplier.PhoneNumber,
                Email = supplier.Email,
                Address = supplier.Address,
                Notes = supplier.Notes,
                OpeningBalance = supplier.CurrentBalance
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SupplierFormViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);
            await _supplierService.UpdateAsync(
                id: vm.Id,
                name: vm.Name,
                companyName: vm.CompanyName,
                phoneNumber: vm.PhoneNumber,
                email: vm.Email,
                address: vm.Address,
                notes: vm.Notes,
                currentBalance: vm.OpeningBalance,
                isActive: true
            );
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var supplier = await _supplierService.GetByIdAsync(id);
            return View(supplier);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, bool permanent = false)
        {
            try
            {
                await _supplierService.DeleteAsync(id, permanent);
                TempData["Success"] = "تمت العملية بنجاح";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Invoices(int id)
        {
            var supplier = await _supplierService.GetByIdAsync(id);
            var invoices = await _db.Invoices
                .Where(i => i.SupplierId == id)
                .Select(i => new AlMuasasa.Application.Features.Invoices.DTOs.InvoiceListItemDto
                {
                    Id = i.Id,
                    InvoiceDate = i.InvoiceDate,
                    TotalAmount = i.TotalAmount,
                    Status = i.Status,
                    InvoiceType = i.Type
                })
                .ToListAsync();
            return View(new SupplierInvoicesViewModel { Supplier = supplier, Invoices = invoices });
        }

        public async Task<IActionResult> AccountStatement(int id, DateTime? startDate = null, DateTime? endDate = null)
        {
            var statement = await _supplierService.GetAccountStatementAsync(id, startDate, endDate);
            return View(statement);
        }

        [HttpGet]
        public async Task<IActionResult> AccountStatementPrint(int id, DateTime? startDate, DateTime? endDate)
        {
            // استدعاء نفس الدالة التي تجلب بيانات كشف الحساب
            var statement = await _supplierService.GetAccountStatementAsync(id, startDate, endDate);

            // تمرير البيانات لصفحة الطباعة الجديدة
            return View(statement);
        }


        [HttpGet]
        public async Task<IActionResult> ProcessPayment(int id)
        {
            var supplier = await _db.Suppliers.FirstOrDefaultAsync(s => s.Id == id);
            if (supplier == null) return NotFound();

            // جلب فواتير المشتريات الآجلة المعلقة فقط لهذا المورد
            var pendingInvoices = await _db.Invoices
                .Where(i => i.SupplierId == id
                         && i.IsActive
                         && i.PaymentType == Domain.Common.PaymentType.Credit
                         && i.IsPendingPayment)
                .Select(i => new SelectListItem
                {
                    Value = i.Id.ToString(),
                    Text = $"فاتورة رقم {i.Id} (المتبقي: {i.RemainingAmount} ج.م)"
                })
                .ToListAsync();

            var viewModel = new ProcessSupplierPaymentViewModel
            {
                SupplierId = id,
                AvailableInvoices = pendingInvoices
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(ProcessSupplierPaymentViewModel vm)
        {
            var invoice = await _db.Invoices
                .FirstOrDefaultAsync(i => i.Id == vm.InvoiceId && i.SupplierId == vm.SupplierId && i.IsActive);

            if (invoice == null)
            {
                ModelState.AddModelError(nameof(vm.InvoiceId), "الفاتورة المحددة غير موجودة أو غير تابعة لهذا المورد.");
            }
            else
            {
                if (vm.Amount > invoice.RemainingAmount)
                {
                    ModelState.AddModelError(nameof(vm.Amount), $"المبلغ المدخل ({vm.Amount}) أكبر من المبلغ المتبقي على الفاتورة ({invoice.RemainingAmount}).");
                }
            }

            if (!ModelState.IsValid)
            {
                vm.AvailableInvoices = await _db.Invoices
                    .Where(i => i.SupplierId == vm.SupplierId && i.IsActive && i.PaymentType == Domain.Common.PaymentType.Credit && i.IsPendingPayment)
                    .Select(i => new SelectListItem { Value = i.Id.ToString(), Text = $"فاتورة رقم {i.Id} (المتبقي: {i.RemainingAmount} ج.م)" })
                    .ToListAsync();
                return View(vm);
            }

            // 1. تحديث حسابات الفاتورة
            invoice.PaidAmount += vm.Amount;
            invoice.RemainingAmount -= vm.Amount;

            if (invoice.RemainingAmount <= 0.01m)
            {
                invoice.RemainingAmount = 0;
                invoice.IsPendingPayment = false;
                invoice.Status = Domain.Common.InvoiceStatus.Finalized;
            }
            invoice.UpdatedAt = DateTime.UtcNow;
            _db.Invoices.Update(invoice); // إعلام الـ EF بالتعديل

            // 2. تحديث مديونية المورد (إنقاص المديونية لأننا سددنا له)
            var supplier = await _db.Suppliers.FindAsync(vm.SupplierId);
            if (supplier != null)
            {
                // تأكد من اسم الخاصية عندك (هل هي CurrentDebt أم CurrentBalance)
                supplier.CurrentBalance -= vm.Amount;
                if (supplier.CurrentBalance < 0) supplier.CurrentBalance = 0;
                _db.Suppliers.Update(supplier);
            }

            // 3. سحب حقيقي من الخزنة وحفظها
            var safe = await _db.StoreSafe.FirstOrDefaultAsync(s => s.IsActive);
            if (safe == null) throw new InvalidOperationException("لا توجد خزنة نشطة للسحب منها.");

            safe.CurrentBalance -= vm.Amount; // أو safe.Withdraw(vm.Amount) لو عندك الميثود بتطرح مباشرة
            _db.StoreSafe.Update(safe);

            // 4. تسجيل السجل في جدول الـ Payments
            var newPayment = new Payment
            {
                SupplierId = vm.SupplierId,
                InvoiceId = vm.InvoiceId,
                Amount = vm.Amount,
                PaymentDate = DateTime.UtcNow,
                PaymentMethod = "Cash",
                Notes = vm.Notes,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Payments.Add(newPayment);

            // حفظ كل التغييرات في دقة واحدة (Atomic Transaction)
            await _db.SaveChangesAsync();


            return RedirectToAction(nameof(AccountStatement), new { id = vm.SupplierId });
        }

    }
}
