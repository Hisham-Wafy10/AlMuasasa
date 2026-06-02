using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Dashboard
{
    public interface IDashboardService
    {
        Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
    }
}
