using Fundwise.Models;
using Fundwise.Models.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Fundwise.Controllers;

[Authorize]
public class TransactionController : Controller
{
    private readonly IAccountRepository _accounts; private readonly IMiniAccountRepository _minis;
    private readonly ITransactionService _service; private readonly UserManager<ApplicationUser> _users;
    public TransactionController(IAccountRepository accounts, IMiniAccountRepository minis, ITransactionService service, UserManager<ApplicationUser> users)
    { _accounts = accounts; _minis = minis; _service = service; _users = users; }

    private async Task<WalletContext?> WalletAsync(int? miniId)
    {
        var user = await _users.GetUserAsync(User); if (user == null) return null;
        var account = await _accounts.GetByUserIdAsync(user.Id); if (account == null) return null;
        var minis = (await _minis.GetByAccountIdAsync(account.Id)).Where(m => !m.IsDeleted).ToList();
        var selected = miniId.HasValue ? minis.FirstOrDefault(m => m.Id == miniId) : null;
        if (miniId.HasValue && selected == null) return null;
        var summary = new AccountSummary { Total = account.Balance, Allocated = minis.Where(m => m.Balance > 0).Sum(m => m.Balance), Overspent = minis.Sum(m => m.Overspent) };
        return new WalletContext { Account = account, Mini = selected, Summary = summary };
    }

    public async Task<IActionResult> Send(int? mini) => await RenderFormAsync("Send", mini);
    public async Task<IActionResult> Receive(int? mini) => await RenderFormAsync("Receive", mini);
    public async Task<IActionResult> PayBill(int? mini) => await RenderFormAsync("PayBill", mini);
    public async Task<IActionResult> TopUp(int? mini) => await RenderFormAsync("TopUp", mini);
    private async Task<IActionResult> RenderFormAsync(string view, int? mini)
    { var wallet = await WalletAsync(mini); if (wallet == null) return NotFound(); ViewData["IsMini"] = wallet.IsMini; return View(view, wallet); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(TxnForm form)
    {
        if (!ModelState.IsValid) return BadRequest(new { success = false, message = "Please check the form inputs.", errors = ModelState.Where(x => x.Value != null && x.Value.Errors.Count > 0).ToDictionary(x => x.Key, x => x.Value!.Errors[0].ErrorMessage) });
        var user = await _users.GetUserAsync(User); if (user == null) return Unauthorized();
        var outcome = await _service.SubmitAsync(user.Id, form);
        if (outcome.Errors.Count > 0) return BadRequest(new { success = outcome.Success, requiresConfirm = outcome.RequiresConfirm, message = outcome.Message, errors = outcome.Errors });
        if (!outcome.Success && !outcome.RequiresConfirm) return BadRequest(new { success = false, requiresConfirm = false, message = outcome.Message, errors = new Dictionary<string,string>() });
        return Ok(new { success = outcome.Success, requiresConfirm = outcome.RequiresConfirm, message = outcome.Message, errors = outcome.Errors });
    }
}
