using Fundwise.Models;
using Fundwise.Models.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Fundwise.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IAccountRepository _accounts;
    private readonly IMiniAccountRepository _minis;
    private readonly UserManager<ApplicationUser> _users;
    public HomeController(IAccountRepository accounts, IMiniAccountRepository minis, UserManager<ApplicationUser> users)
    { _accounts = accounts; _minis = minis; _users = users; }

    public async Task<IActionResult> Index(int? mini, bool main = false)
    {
        var user = await _users.GetUserAsync(User); if (user == null) return Challenge();
        var account = await _accounts.GetByUserIdAsync(user.Id); if (account == null) return NotFound("Main account was not found.");
        var minis = (await _minis.GetByAccountIdAsync(account.Id)).Where(m => !m.IsDeleted).ToList();
        var summary = new AccountSummary { Total = account.Balance, Allocated = minis.Where(m => m.Balance > 0).Sum(m => m.Balance), Overspent = minis.Sum(m => m.Overspent) };
        MiniAccount? selected = null;

        // Explicit main=true navigation always returns to the main account.
        // When no wallet is given, the last selected mini wallet is restored from the session,
        // but a stale, deleted or locked value silently falls back to the main account.
        var restored = false;
        if (main)
        {
            HttpContext.Session.Remove("LastSelectedMiniAccountId");
            mini = null;
        }
        else if (!mini.HasValue)
        {
            mini = HttpContext.Session.GetInt32("LastSelectedMiniAccountId");
            restored = mini.HasValue;
        }

        if (mini.HasValue && restored)
        {
            selected = minis.FirstOrDefault(m => m.Id == mini.Value);
            if (selected == null || summary.IsLocked)
            {
                HttpContext.Session.Remove("LastSelectedMiniAccountId");
                selected = null;
            }
        }
        else if (mini.HasValue)
        {
            if (summary.IsLocked)
            {
                TempData["Error"] = "Mini accounts are locked while allocated balances exceed the main balance.";
                return RedirectToAction("Index", "Accounts");
            }
            selected = minis.FirstOrDefault(m => m.Id == mini.Value);
            if (selected == null)
            {
                HttpContext.Session.Remove("LastSelectedMiniAccountId");
                return NotFound("Mini-account not found.");
            }
        }
        if (selected != null) HttpContext.Session.SetInt32("LastSelectedMiniAccountId", selected.Id);
        var wallet = new WalletContext { Account = account, Mini = selected, Summary = summary };
        ViewData["IsMini"] = wallet.IsMini;
        return View(wallet);
    }

    [AllowAnonymous] public IActionResult Error() => View();
}
