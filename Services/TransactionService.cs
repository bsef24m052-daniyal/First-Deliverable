using Fundwise.Models;
using Fundwise.Models.Interfaces;
using Fundwise.Hubs;
using Fundwise.ViewComponents;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;

namespace Fundwise.Models.Services;

public class TransactionService : ITransactionService
{
    private readonly IAccountRepository _accounts;
    private readonly IMiniAccountRepository _minis;
    private readonly ITransactionRepository _transactions;
    private readonly IHubContext<NotificationsHub> _hub;
    private readonly IMemoryCache _cache;
    private readonly ILogger<TransactionService> _logger;

    public TransactionService(IAccountRepository accounts, IMiniAccountRepository minis,
        ITransactionRepository transactions, IHubContext<NotificationsHub> hub, IMemoryCache cache,
        ILogger<TransactionService> logger)
    {
        _accounts = accounts;
        _minis = minis;
        _transactions = transactions;
        _hub = hub;
        _cache = cache;
        _logger = logger;
    }

    public async Task<TxnOutcome> SubmitAsync(string userId, TxnForm form)
    {
        var account = await _accounts.GetByUserIdAsync(userId);
        if (account == null) return TxnOutcome.Fail("Main account not found.");
        if (form.Amount <= 0 || form.Amount > 10_000_000m)
            return TxnOutcome.Fail("Enter an amount between Rs 1 and Rs 10,000,000.");

        var type = form.Type?.Trim();
        if (type == null || !TxnTypes.All.Contains(type))
            return TxnOutcome.Fail("Transaction type is not supported.");
        if (type == TxnTypes.Send && (string.IsNullOrWhiteSpace(form.Reference) || form.Reference.Length < 10 || form.Reference.Length > 16 || form.Reference.Any(ch => !char.IsDigit(ch))))
            return TxnOutcome.Fail("Enter a valid 10-16 digit recipient number.");
        if (type == TxnTypes.Bill && (string.IsNullOrWhiteSpace(form.Category) || !new[] { "Electricity", "Gas", "Water", "Internet" }.Contains(form.Category)))
            return TxnOutcome.Fail("Please select a valid bill category.");
        if (type == TxnTypes.TopUp && (string.IsNullOrWhiteSpace(form.Category) || !new[] { "Jazz", "Telenor", "Zong", "Ufone" }.Contains(form.Category)))
            return TxnOutcome.Fail("Please select a valid mobile operator.");
        if (type == TxnTypes.Bill && (string.IsNullOrWhiteSpace(form.Reference) || form.Reference.Length != 14 || form.Reference.Any(ch => !char.IsDigit(ch))))
            return TxnOutcome.Fail("Enter a valid 14-digit consumer number.");
        if (type == TxnTypes.TopUp && (string.IsNullOrWhiteSpace(form.Reference) || form.Reference.Length != 11 || form.Reference.Any(ch => !char.IsDigit(ch))))
            return TxnOutcome.Fail("Enter a valid 11-digit mobile number.");
        if (form.Note?.Length > 200) return TxnOutcome.Fail("Note must be 200 characters or fewer.");
        if ((type == TxnTypes.Bill || type == TxnTypes.TopUp) && CardFreezeState.IsFrozen(account.Id, form.Mini))
            return TxnOutcome.Fail("This card is frozen. Bill payments and top ups are blocked.");

        MiniAccount? mini = null;
        decimal overdraftLimit = 0m;
        if (form.Mini.HasValue)
        {
            mini = await _minis.GetByIdAsync(form.Mini.Value, account.Id);
            if (mini == null) return TxnOutcome.Fail("Mini-account was not found.");
            if (type != TxnTypes.Receive)
            {
                var activeMinis = (await _minis.GetByAccountIdAsync(account.Id)).Where(m => !m.IsDeleted).ToList();
                var otherAllocated = activeMinis.Where(m => m.Id != mini.Id && m.Balance > 0).Sum(m => m.Balance);
                var maximumSpend = Math.Max(0m, account.Balance - otherAllocated);
                // The SQL guard uses a negative-balance limit derived from the amount
                // this wallet can spend while preserving other mini-account balances.
                overdraftLimit = Math.Max(0m, maximumSpend - mini.Balance);
                if (form.Amount > maximumSpend)
                    return TxnOutcome.Fail("This transaction exceeds the mini-account balance and available unallocated amount.");
                if (form.Amount > mini.Balance && !form.Confirmed)
                {
                    var amountBeyondBalance = form.Amount - mini.Balance;
                    return TxnOutcome.Confirm($"This will exceed the mini-account balance by Rs {amountBeyondBalance:N2}. Continue?");
                }
            }
        }
        else if (type != TxnTypes.Receive)
        {
            var activeMinis = (await _minis.GetByAccountIdAsync(account.Id)).Where(m => !m.IsDeleted).ToList();
            var allocated = activeMinis.Where(m => m.Balance > 0).Sum(m => m.Balance);
            var mainAvailable = Math.Max(0m, account.Balance - allocated);
            if (form.Amount > mainAvailable)
                return TxnOutcome.Fail("Insufficient unallocated main-account balance.");
        }

        var movement = new WalletMovement
        {
            AccountId = account.Id,
            MiniAccountId = mini?.Id,
            Type = type,
            IsCredit = type == TxnTypes.Receive,
            Amount = form.Amount,
            Counterparty = form.Counterparty?.Trim(),
            Reference = form.Reference?.Trim(),
            Category = form.Category?.Trim(),
            Note = form.Note?.Trim(),
            MiniAccountName = mini?.Name
        };

        bool saved = await _transactions.ApplyMovementAsync(movement, overdraftLimit);
        if (!saved)
            return TxnOutcome.Fail("Balance changed or transaction could not be completed. Refresh and try again.");

        // A successful transaction invalidates the short-lived activity cache.
        _cache.Remove(RecentTransactionsViewComponent.CacheKey(userId, null));
        if (form.Mini.HasValue) _cache.Remove(RecentTransactionsViewComponent.CacheKey(userId, form.Mini.Value));

        // SignalR delivers a notification only to this authenticated user's connections.
        try
        {
            await _hub.Clients.Group($"user:{userId}").SendAsync("ReceiveNotification", new
            {
                title = "Transaction completed",
                message = $"{NotificationLabel(type)}: Rs {form.Amount:N2}",
                createdAt = DateTimeOffset.UtcNow
            });
        }
        catch (Exception ex)
        {
            // A notification outage must not turn an already-committed transaction into a failed response.
            _logger.LogWarning(ex, "Could not send SignalR notification for user {UserId}.", userId);
        }

        return TxnOutcome.Ok("Transaction completed (demo only).");
    }

    private static string NotificationLabel(string type) => type switch
    {
        TxnTypes.Send => "Money sent",
        TxnTypes.Receive => "Money received",
        TxnTypes.Bill => "Bill paid",
        TxnTypes.TopUp => "Top up completed",
        _ => type
    };
}
