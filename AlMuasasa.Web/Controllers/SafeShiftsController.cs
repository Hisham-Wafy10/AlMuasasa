using AlMuasasa.Application.Features.SafeShifts;
using AlMuasasa.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlMuasasa.Web.Controllers
{
    public class SafeShiftsController : BaseController
    {
        private readonly ISafeShiftService _shiftService;
        private readonly IUnitOfWork _uow;

        public SafeShiftsController(ISafeShiftService shiftService, IUnitOfWork uow)
        {
            _shiftService = shiftService;
            _uow = uow;
        }

        [HttpGet]
        public async Task<IActionResult> GetActiveShift()
        {
            var shift = await _shiftService.GetActiveShiftAsync();
            return Ok(new { success = true, shift });
        }

        [HttpPost]
        public async Task<IActionResult> OpenShift([FromBody] OpenShiftRequest request)
        {
            try
            {
                var safe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive);
                if (safe == null)
                    return BadRequest(new { success = false, message = "لا توجد خزنة نشطة" });

                var shiftId = await _shiftService.OpenShiftAsync(
                    initialBalance: request.InitialBalance ?? safe.CurrentBalance,
                    notes: request.Notes,
                    openedBy: request.OpenedBy
                );
                return Ok(new { success = true, shiftId, message = "تم فتح الوردية بنجاح" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "حدث خطأ غير متوقع: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CloseShift([FromBody] CloseShiftRequest request)
        {
            try
            {
                await _shiftService.CloseShiftAsync(
                    notes: request.Notes,
                    closedBy: request.ClosedBy
                );
                return Ok(new { success = true, message = "تم إغلاق الوردية بنجاح" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "حدث خطأ غير متوقع: " + ex.Message });
            }
        }
    }

    public class OpenShiftRequest
    {
        public decimal? InitialBalance { get; set; }
        public string? Notes { get; set; }
        public string? OpenedBy { get; set; }
    }

    public class CloseShiftRequest
    {
        public string? Notes { get; set; }
        public string? ClosedBy { get; set; }
    }
}
