using Fundwise.Models;

namespace Fundwise.Models.Interfaces
{
    public interface IAccountRepository
    {
        Task<Account?> GetByUserIdAsync(string userId);
        Task<Account?> GetByAccountIdAsync(int accountId);
    }
}