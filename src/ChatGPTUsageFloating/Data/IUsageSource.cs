using System.Threading;
using System.Threading.Tasks;
namespace ChatGPTUsageFloating.Data
{
    public interface IUsageSource
    {
        Task<UsageReadResult> ReadLatestAsync(CancellationToken cancellationToken);
    }
}
