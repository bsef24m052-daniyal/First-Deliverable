using Fundwise.Models.Interfaces;
using Fundwise.Models.GenericRepository;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Fundwise.Models;

namespace Fundwise.ViewComponents;

public class RecentTransactionsViewComponent : ViewComponent
{
    private readonly IRepository<Account> _accounts;
    private readonly ITransactionRepository _transactions;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IMemoryCache _cache;

    public RecentTransactionsViewComponent(IRepository<Account> accounts,
        ITransactionRepository transactions, UserManager<ApplicationUser> users,
        IMemoryCache cache)
    {
        _accounts = accounts;
        _transactions = transactions;
        _users = users;
        _cache = cache;
    }

    /// <summary>One cache entry per user and wallet (main account or a single mini account).</summary>
    public static string CacheKey(string userId, int? miniId) =>
        $"recent-transactions:{userId}:{(miniId.HasValue ? "mini-" + miniId.Value : "main")}";

    public async Task<IViewComponentResult> InvokeAsync(int? miniId = null)
    {
        // Reads the id from the claims, so a cache hit needs no database query at all.
        var userId = _users.GetUserId(HttpContext.User);
        ViewData["MiniId"] = miniId;
        if (string.IsNullOrEmpty(userId)) return View(Array.Empty<BankTransaction>());

        var cacheKey = CacheKey(userId, miniId);
        if (!_cache.TryGetValue(cacheKey, out IReadOnlyList<BankTransaction>? items))
        {
            var account = (await _accounts.FindAsync(a => a.UserId == userId)).FirstOrDefault();
            if (account == null)
            {
                items = Array.Empty<BankTransaction>();
            }
            else if (miniId.HasValue)
            {
                // Only this user's own transactions are queried, so a foreign mini id simply returns nothing.
                items = (await _transactions.GetByAccountIdAsync(account.Id))
                    .Where(t => t.MiniAccountId == miniId.Value).Take(5).ToList();
            }
            else
            {
                items = (await _transactions.GetRecentByAccountIdAsync(account.Id, 5)).ToList();
            }

            _cache.Set(cacheKey, items, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
            });
        }

        return View(items ?? Array.Empty<BankTransaction>());
    }
}
