using Fundwise.Models;

namespace Fundwise.Models.Interfaces
{
    public interface IMiniAccountRepository
    {
        Task<IEnumerable<MiniAccount>> GetByAccountIdAsync(int accountId);

        Task<MiniAccount?> GetByIdAsync(int miniAccountId, int accountId);

        Task<int> CreateAsync(MiniAccount miniAccount);

        Task<bool> UpdateAsync(MiniAccount miniAccount);

        Task<bool> SoftDeleteAsync(int miniAccountId, int accountId);
    }
}