using Fundwise.Models;
using Fundwise.Models.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Fundwise.Models.Services;

namespace Fundwise.Controllers;

[Authorize]
public class CardsController : Controller
{
    private readonly IAccountRepository _accounts; private readonly IMiniAccountRepository _minis; private readonly UserManager<ApplicationUser> _users;
    public CardsController(IAccountRepository accounts, IMiniAccountRepository minis, UserManager<ApplicationUser> users) { _accounts=accounts; _minis=minis; _users=users; }
    private async Task<WalletContext?> GetWalletAsync(int? mini)
    {
        var user=await _users.GetUserAsync(User); if(user==null)return null; var account=await _accounts.GetByUserIdAsync(user.Id); if(account==null)return null;
        var minis=(await _minis.GetByAccountIdAsync(account.Id)).Where(m=>!m.IsDeleted).ToList(); var selected=mini.HasValue?minis.FirstOrDefault(m=>m.Id==mini):null; if(mini.HasValue&&selected==null)return null;
        var sum=new AccountSummary { Total=account.Balance, Allocated=minis.Where(m=>m.Balance>0).Sum(m=>m.Balance), Overspent=minis.Sum(m=>m.Overspent) };
        var wallet=new WalletContext { Account=account, Mini=selected, Summary=sum }; return wallet;
    }
    public async Task<IActionResult> Index(int? mini)
    {
        var wallet=await GetWalletAsync(mini); if(wallet==null)return NotFound(); var frozen=CardFreezeState.IsFrozen(wallet.Account.Id, wallet.MiniId);
        // These are mock values for display only, never a usable payment card.
        var card=new Card { Id=1, AccountId=wallet.Account.Id, MiniAccountId=wallet.MiniId, CardNumber="0000000000000000", HolderName=wallet.Account.HolderName, Expiry="12/30", Cvv="000", IsFrozen=frozen };
        ViewData["IsMini"]=wallet.IsMini; return View(new CardVm { Wallet=wallet, Card=card });
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int? mini)
    {
        var wallet=await GetWalletAsync(mini); if(wallet==null)return NotFound(); var frozen=CardFreezeState.Toggle(wallet.Account.Id, wallet.MiniId); return Json(new { success=true, frozen });
    }
}
