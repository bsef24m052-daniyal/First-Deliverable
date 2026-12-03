using Fundwise.Models;

namespace Fundwise.Models.Interfaces
{
    public interface ITransactionRepository
    {
        Task<IEnumerable<BankTransaction>> GetRecentByAccountIdAsync(
            int accountId, int count);

        Task<IEnumerable<BankTransaction>> GetByAccountIdAsync(
            int accountId);

    Task<bool> ApplyMovementAsync(WalletMovement movement, decimal overdraftLimit);
    }
}