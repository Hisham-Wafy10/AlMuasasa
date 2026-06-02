using AlMuasasa.Application.Common.Exceptions;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Safe
{
    public class SafeService : ISafeService
    {
        private readonly IUnitOfWork _uow;

        public SafeService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<decimal> GetBalanceAsync(CancellationToken cancellationToken = default)
        {
            var safe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (safe == null)
                throw new NotFoundException(nameof(StoreSafe), 1);
            return safe.CurrentBalance;
        }

        public async Task DepositAsync(decimal amount, CancellationToken cancellationToken = default)
        {
            var safe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (safe == null)
                throw new NotFoundException(nameof(StoreSafe), 1);
            safe.Deposit(amount);
            _uow.StoreSafes.Update(safe);
            await _uow.SaveChangesAsync(cancellationToken);
        }

        public async Task WithdrawAsync(decimal amount, CancellationToken cancellationToken = default)
        {
            var safe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (safe == null)
                throw new NotFoundException(nameof(StoreSafe), 1);
            safe.Withdraw(amount);
            _uow.StoreSafes.Update(safe);
            await _uow.SaveChangesAsync(cancellationToken);
        }
    }
}
