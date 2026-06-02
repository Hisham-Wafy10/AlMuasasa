using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Safe
{
    public interface ISafeService
    {
        Task<decimal> GetBalanceAsync(CancellationToken cancellationToken = default);
        Task DepositAsync(decimal amount, CancellationToken cancellationToken = default);
        Task WithdrawAsync(decimal amount, CancellationToken cancellationToken = default);
    }
}
