using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.SafeShifts
{
    public class SafeShiftService : ISafeShiftService
    {
        private readonly IUnitOfWork _uow;

        public SafeShiftService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<ActiveShiftDto?> GetActiveShiftAsync(CancellationToken cancellationToken = default)
        {
            var activeShift = await _uow.SafeShifts.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (activeShift == null)
                return null;

            return new ActiveShiftDto
            {
                Id = activeShift.Id,
                OpenedAt = activeShift.OpenedAt,
                InitialBalance = activeShift.InitialBalance,
                NetBalance = activeShift.NetBalance,
                OpenedBy = activeShift.OpenedBy,
                Notes = activeShift.Notes
            };
        }

        public async Task<int> OpenShiftAsync(decimal initialBalance, string? notes, string? openedBy, CancellationToken cancellationToken = default)
        {
            var activeShift = await _uow.SafeShifts.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (activeShift != null)
                throw new InvalidOperationException("يوجد وردية نشطة بالفعل. يجب إغلاق الوردية الحالية أولاً.");

            var safe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (safe == null)
                throw new InvalidOperationException("لا توجد خزنة نشطة في النظام.");

            var shift = SafeShift.Create(initialBalance, openedBy);
            shift.Notes = notes;
            shift.StoreSafeId = safe.Id;

            _uow.SafeShifts.Add(shift);
            await _uow.SaveChangesAsync(cancellationToken);

            return shift.Id;
        }

        public async Task CloseShiftAsync(string? notes, string? closedBy, CancellationToken cancellationToken = default)
        {
            var activeShift = await _uow.SafeShifts.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (activeShift == null)
                throw new InvalidOperationException("لا توجد وردية نشطة لإغلاقها.");

            var safe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (safe == null)
                throw new InvalidOperationException("لا توجد خزنة نشطة في النظام.");

            var shiftNetBalance = activeShift.NetBalance;
            var difference = shiftNetBalance - activeShift.InitialBalance;

            safe.AdjustBalance(difference);
            _uow.StoreSafes.Update(safe);

            activeShift.Close(shiftNetBalance, closedBy);
            if (!string.IsNullOrWhiteSpace(notes))
            {
                activeShift.Notes = (activeShift.Notes ?? "") + " | " + notes;
            }

            _uow.SafeShifts.Update(activeShift);
            await _uow.SaveChangesAsync(cancellationToken);
        }
    }
}
