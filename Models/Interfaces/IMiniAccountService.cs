
namespace Fundwise.Models.Interfaces
{
    public interface IMiniAccountService
    {
        Task<IEnumerable<MiniAccount>> GetAllAsync(string userId);

        Task<MiniAccount?> GetAsync(string userId, int miniAccountId);

        Task<OpResult> CreateAsync(string userId, MiniAccountForm form);

        Task<OpResult> UpdateAsync(string userId, MiniAccountForm form);

        Task<OpResult> DeleteAsync(string userId, int miniAccountId);
    }
}