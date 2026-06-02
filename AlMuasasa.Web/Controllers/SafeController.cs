using AlMuasasa.Application.Features.Safe;
using AlMuasasa.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AlMuasasa.Web.Controllers
{
    public class SafeController : BaseController
    {
        private readonly ISafeService _safeService;
        private readonly ILogger<SafeController> _logger;
        private readonly IUnitOfWork _uow;

        public SafeController(ISafeService safeService, ILogger<SafeController> logger, IUnitOfWork uow)
        {
            _safeService = safeService;
            _logger = logger;
            _uow = uow;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetBalance()
        {
            try
            {
                var balance = await _safeService.GetBalanceAsync();
                return Ok(new { success = true, balance });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ أثناء جلب رصيد الخزنة");
                return StatusCode(500, new { success = false, message = "حدث خطأ أثناء جلب الرصيد" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Deposit([FromBody] SafeDepositRequest request)
        {
            try
            {
                await _safeService.DepositAsync(request.Amount);
                return Ok(new { success = true, message = "تم الإيداع بنجاح" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ أثناء عملية الإيداع");
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Withdraw([FromBody] SafeWithdrawRequest request)
        {
            try
            {
                await _safeService.WithdrawAsync(request.Amount);
                return Ok(new { success = true, message = "تم السحب بنجاح" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ أثناء عملية السحب");
                return StatusCode(500, new { success = false, message = "حدث خطأ غير متوقع" });
            }
        }
    }

    public class SafeDepositRequest
    {
        public decimal Amount { get; set; }
    }

    public class SafeWithdrawRequest
    {
        public decimal Amount { get; set; }
    }
}
