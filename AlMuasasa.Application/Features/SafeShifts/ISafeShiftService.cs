using System;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.SafeShifts
{
    public interface ISafeShiftService
    {
        Task<ActiveShiftDto?> GetActiveShiftAsync(CancellationToken cancellationToken = default);
        Task<int> OpenShiftAsync(decimal initialBalance, string? notes, string? openedBy, CancellationToken cancellationToken = default);
        Task CloseShiftAsync(string? notes, string? closedBy, CancellationToken cancellationToken = default);
    }

    public class ActiveShiftDto
    {
        public int Id { get; set; }
        public DateTime OpenedAt { get; set; }
        public decimal InitialBalance { get; set; }
        public decimal NetBalance { get; set; }
        public string? OpenedBy { get; set; }
        public string? Notes { get; set; }
        public decimal Difference => NetBalance - InitialBalance;
    }
}
