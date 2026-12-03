using Fundwise.Models;
using Fundwise.Models.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Fundwise.Controllers;

[Authorize]
public class PaymentsController : Controller
{
    private readonly IAccountRepository _accounts; private readonly IMiniAccountRepository _minis; private readonly ITransactionRepository _transactions; private readonly UserManager<ApplicationUser> _users;
    public PaymentsController(IAccountRepository accounts, IMiniAccountRepository minis, ITransactionRepository transactions, UserManager<ApplicationUser> users)
    { _accounts=accounts; _minis=minis; _transactions=transactions; _users=users; }
    private async Task<StatementVm?> BuildAsync(string? type,int? mini)
    {
        var user=await _users.GetUserAsync(User); if(user==null)return null; var account=await _accounts.GetByUserIdAsync(user.Id); if(account==null)return null;
        var minis=(await _minis.GetByAccountIdAsync(account.Id)).Where(m=>!m.IsDeleted).ToList(); var selected=mini.HasValue?minis.FirstOrDefault(m=>m.Id==mini):null; if(mini.HasValue&&selected==null)return null;
        var summary=new AccountSummary { Total=account.Balance, Allocated=minis.Where(m=>m.Balance>0).Sum(m=>m.Balance), Overspent=minis.Sum(m=>m.Overspent) };
        var wallet=new WalletContext { Account=account, Mini=selected, Summary=summary }; var items=(await _transactions.GetByAccountIdAsync(account.Id)).Where(t=>!t.IsCredit).ToList();
        if(mini.HasValue)items=items.Where(t=>t.MiniAccountId==mini).ToList(); if(!string.IsNullOrEmpty(type)&&type!="all")items=items.Where(t=>t.Type==type).ToList();
        return new StatementVm { Wallet=wallet, Range="all", Type=type, OutgoingOnly=true, Items=items };
    }
    public async Task<IActionResult> Index(int? mini)
    { var vm=await BuildAsync("all",mini); if(vm==null)return NotFound(); ViewData["IsMini"]=vm.Wallet.IsMini; return View(vm); }
    public async Task<IActionResult> List(string type="all",int? mini = null)
    { var vm=await BuildAsync(type,mini); if(vm==null)return NotFound(); return PartialView("_StatementTable",vm); }
}
