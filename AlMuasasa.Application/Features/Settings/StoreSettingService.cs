using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Settings
{
    public class StoreSettingService : IStoreSettingService
    {
        private readonly IUnitOfWork _uow;

        public StoreSettingService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<bool> UpsertAsync(string storeName, string storePhone, string address, string ownerName, string ownerPhone, string cashierName, string employeePhone, StoreType storeType, CancellationToken cancellationToken = default)
        {
            var settings = (await _uow.StoreSettings.GetAllAsync(cancellationToken)).FirstOrDefault();

            if (settings == null)
            {
                settings = new StoreSetting
                {
                    StoreName = storeName,
                    StorePhone = storePhone,
                    Address = address,
                    OwnerName = ownerName,
                    OwnerPhone = ownerPhone,
                    CashierName = cashierName,
                    EmployeePhone = employeePhone,
                    StoreType = storeType
                };
                _uow.StoreSettings.Add(settings);
            }
            else
            {
                settings.StoreName = storeName;
                settings.StorePhone = storePhone;
                settings.Address = address;
                settings.OwnerName = ownerName;
                settings.OwnerPhone = ownerPhone;
                settings.CashierName = cashierName;
                settings.EmployeePhone = employeePhone;
                settings.StoreType = storeType;
                _uow.StoreSettings.Update(settings);
            }

            return await _uow.SaveChangesAsync(cancellationToken) > 0;
        }
    }
}
