using AlMuasasa.Application.Features.Settings;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AlMuasasa.Web.Controllers
{
    public class StoreSettingsController : BaseController
    {
        private readonly IUnitOfWork _uow;
        private readonly IStoreSettingService _settingService;

        public StoreSettingsController(IUnitOfWork uow, IStoreSettingService settingService)
        {
            _uow = uow;
            _settingService = settingService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var settings = (await _uow.StoreSettings.GetAllAsync()).FirstOrDefault();
            var model = settings ?? new StoreSetting();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(StoreSettingsViewModel vm)
        {
            if (!ModelState.IsValid) return View("Index", vm);

            var result = await _settingService.UpsertAsync(
                storeName: vm.StoreName,
                storePhone: vm.StorePhone,
                address: vm.Address,
                ownerName: vm.OwnerName,
                ownerPhone: vm.OwnerPhone,
                cashierName: vm.CashierName,
                employeePhone: vm.EmployeePhone,
                storeType: vm.StoreType
            );

            if (result)
            {
                TempData["Success"] = "تم حفظ بيانات المعرض بنجاح";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", "حدث خطأ أثناء الحفظ");
            return View("Index", vm);
        }
    }

    public class StoreSettingsViewModel
    {
        public string StoreName { get; set; } = null!;
        public string StorePhone { get; set; } = null!;
        public string Address { get; set; } = null!;
        public string OwnerName { get; set; } = null!;
        public string OwnerPhone { get; set; } = null!;
        public string CashierName { get; set; } = null!;
        public string EmployeePhone { get; set; } = null!;
        public StoreType StoreType { get; set; }
    }
}
