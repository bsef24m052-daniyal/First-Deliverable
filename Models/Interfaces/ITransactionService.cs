using Fundwise.Models;
namespace Fundwise.Models.Interfaces;
public interface ITransactionService
{
    Task<TxnOutcome> SubmitAsync(string userId, TxnForm form);
}
