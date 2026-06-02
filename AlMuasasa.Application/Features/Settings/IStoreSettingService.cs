using AlMuasasa.Domain.Common;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Settings
{
    public interface IStoreSettingService
    {
        Task<bool> UpsertAsync(string storeName, string storePhone, string address, string ownerName, string ownerPhone, string cashierName, string employeePhone, StoreType storeType, CancellationToken cancellationToken = default);
    }
}
