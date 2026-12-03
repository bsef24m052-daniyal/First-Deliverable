using Fundwise.Models;
using Fundwise.Models.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Fundwise.Controllers;

[Authorize]
public class StatementController : Controller
{
    private readonly IAccountRepository _accounts; private readonly IMiniAccountRepository _minis; private readonly ITransactionRepository _transactions; private readonly UserManager<ApplicationUser> _users;
    public StatementController(IAccountRepository accounts, IMiniAccountRepository minis, ITransactionRepository transactions, UserManager<ApplicationUser> users)
    { _accounts=accounts; _minis=minis; _transactions=transactions; _users=users; }
    private async Task<StatementVm?> BuildAsync(string? range, int? mini)
    {
        var user=await _users.GetUserAsync(User); if(user==null)return null;
        var account=await _accounts.GetByUserIdAsync(user.Id); if(account==null)return null;
        var minis=(await _minis.GetByAccountIdAsync(account.Id)).Where(m=>!m.IsDeleted).ToList();
        var selected=mini.HasValue?minis.FirstOrDefault(m=>m.Id==mini.Value):null; if(mini.HasValue&&selected==null)return null;
        var summary=new AccountSummary { Total=account.Balance, Allocated=minis.Where(m=>m.Balance>0).Sum(m=>m.Balance), Overspent=minis.Sum(m=>m.Overspent) };
        var wallet=new WalletContext { Account=account, Mini=selected, Summary=summary };
        var items=(await _transactions.GetByAccountIdAsync(account.Id)).ToList();
        if(mini.HasValue) items=items.Where(t=>t.MiniAccountId==mini.Value).ToList();
        DateTime cutoff=range switch { "week"=>DateTime.UtcNow.AddDays(-7), "month"=>DateTime.UtcNow.AddMonths(-1), "year"=>DateTime.UtcNow.AddYears(-1), _=>DateTime.MinValue };
        if(cutoff>DateTime.MinValue) items=items.Where(t=>t.CreatedAt>=cutoff).ToList();
        return new StatementVm { Wallet=wallet, Range=range??"week", Items=items };
    }
    public async Task<IActionResult> Index(string range="week", int? mini = null)
    { var vm=await BuildAsync(range,mini); if(vm==null)return NotFound(); ViewData["IsMini"]=vm.Wallet.IsMini; return View(vm); }
    public async Task<IActionResult> Load(string range="week", int? mini = null)
    { var vm=await BuildAsync(range,mini); if(vm==null)return NotFound(); return PartialView("_StatementTable",vm); }
}
